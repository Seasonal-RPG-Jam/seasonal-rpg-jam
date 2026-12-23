using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VampireService.Core;
using VampireService.Data.Enums;
using VampireService.Systems.Combat;
using VampireService.Systems.Dispatch;
using FMODUnity;

namespace VampireService.Presentation
{
    // Fights are already resolved by the time they get here; this just plays the turn log back.
    public sealed class BattlePresenter : MonoBehaviour
    {
        private const string HighlightColor = "#E06666";

        [SerializeField]
        private GameBootstrap bootstrap;

        [SerializeField]
        private BattleView battleView;

        [SerializeField, Min(0f)]
        private float secondsPerTurn = 0.8f;

        [Header("FMOD Audio")]
        [SerializeField] private EventReference _battleStartSound;
        [SerializeField] private EventReference _hitSound;
        [SerializeField] private EventReference _hurtSound;
        [SerializeField] private EventReference _victorySound;
        [SerializeField] private EventReference _defeatSound;

        private readonly Queue<DispatchResult> pending = new Queue<DispatchResult>();
        private bool skipRequested;
        private bool waitingToClose;

        // Other presenters hold the day result until this is false.
        public bool IsPlaying { get; private set; }
        public event Action PlaybackFinished;

        private void OnEnable()
        {
            bootstrap.Events.DispatchResolved += Enqueue;
            battleView.ContinueClicked += HandleContinue;
        }

        private void OnDisable()
        {
            bootstrap.Events.DispatchResolved -= Enqueue;
            battleView.ContinueClicked -= HandleContinue;

            StopAllCoroutines();
            pending.Clear();
            IsPlaying = false;
        }

        public void CancelPlayback()
        {
            StopAllCoroutines();
            pending.Clear();
            skipRequested = false;
            waitingToClose = false;
            IsPlaying = false;
            battleView?.Hide();
        }


        private void Enqueue(DispatchResult result)
        {
            pending.Enqueue(result);

            // IsPlaying has to flip right away: the day can end in the same frame as this fight.
            if (!IsPlaying)
            {
                IsPlaying = true;
                StartCoroutine(PlayQueue());
            }
        }

        private IEnumerator PlayQueue()
        {
            while (pending.Count > 0)
            {
                yield return Play(pending.Dequeue());
            }

            battleView.Hide();
            IsPlaying = false;
            PlaybackFinished?.Invoke();
        }

        private IEnumerator Play(DispatchResult result)
        {
            var combat = result.Combat;
            var agent = combat.Agent;
            var npc = combat.Npc;
            int agentHp = agent.StartingHp;
            int npcHp = npc.StartingHp;

            skipRequested = false;
            waitingToClose = false;

            battleView.Show(agent.Name, npc.Name, result.Agent.Definition.Portrait, result.Npc.Archetype.Icon);
            PlayOneShotSafe(_battleStartSound);

            battleView.SetContinueText("SKIP");
            battleView.SetAgentStats(agentHp, agent.Stats.MaxHp, agent.Stats.Attack, agent.Stats.Defense);
            battleView.SetNpcStats(npcHp, npc.Stats.MaxHp, npc.Stats.Attack, npc.Stats.Defense);

            foreach (var turn in combat.Turns)
            {
                yield return Wait(secondsPerTurn);

                bool agentAttacking = turn.Attacker == CombatSide.Agent;
                string attacker = agentAttacking ? agent.Name : npc.Name;
                string defender = agentAttacking ? npc.Name : agent.Name;

                if (agentAttacking)
                {
                    npcHp = turn.DefenderHpAfter;
                    if (turn.Damage > 0)
                        PlayOneShotSafe(_hitSound);
                    battleView.SetNpcStats(npcHp, npc.Stats.MaxHp, npc.Stats.Attack, npc.Stats.Defense);
                }
                else
                {
                    agentHp = turn.DefenderHpAfter;
                    if (turn.Damage > 0)
                        PlayOneShotSafe(_hurtSound);
                    battleView.SetAgentStats(agentHp, agent.Stats.MaxHp, agent.Stats.Attack, agent.Stats.Defense);
                }

                battleView.AddLine(
                    $"{Highlight(attacker)} attacked for {Highlight(turn.Attack)} damage! "
                        + $"{Highlight(defender)} took {Highlight(turn.Damage)} damage!"
                );
            }

            yield return Wait(secondsPerTurn);
            battleView.AddLine(ResultLine(result));
            battleView.AddLine(
                $"{Highlight(agent.Name)}'s energy: {Highlight(result.EnergyBefore)} -> {Highlight(result.EnergyAfter)}"
            );

            battleView.SetOutcome(result.Combat.AgentWon);
            battleView.SetContinueText("CONTINUE");
            PlayOneShotSafe(result.Combat.AgentWon ? _victorySound : _defeatSound);

            waitingToClose = true;

            while (waitingToClose)
            {
                yield return null;
            }
        }

        private static string ResultLine(DispatchResult result)
        {
            var combat = result.Combat;

            if (combat.AgentWon)
                return $"{Highlight(combat.Npc.Name)} was defeated! Collected 1 {Highlight(result.Npc.BloodType)} blood!";
            if (combat.EndReason == CombatEndReason.Stalemate)
                return "Neither side could land a hit. No blood was collected!";

            return $"{Highlight(combat.Agent.Name)} was defeated! No blood was collected!";
        }

        // Skip jumps to the end of the fight; it doesn't close it.
        private IEnumerator Wait(float seconds)
        {
            float elapsed = 0f;
            while (elapsed < seconds && !skipRequested)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        private void HandleContinue()
        {
            if (waitingToClose)
                waitingToClose = false;
            else
                skipRequested = true;
        }

        private static string Highlight(object value)
        {
            return $"<color={HighlightColor}>{value}</color>";
        }

        private static void PlayOneShotSafe(EventReference evt)
        {
            if (!evt.IsNull)
                RuntimeManager.PlayOneShot(evt);
        }
    }
}
