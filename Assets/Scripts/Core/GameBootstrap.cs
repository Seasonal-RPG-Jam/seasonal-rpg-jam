using UnityEngine;
using VampireService.Data;
using VampireService.Systems.Combat;
using VampireService.Systems.Day;
using VampireService.Systems.Dispatch;
using VampireService.Systems.Progression;
using VampireService.Systems.Spawning;

namespace VampireService.Core
{
    // The only place services get built. Everything else receives what it needs through constructors.
    // Runs early so other scripts can subscribe to Events in OnEnable, before the run starts in Start.
    [DefaultExecutionOrder(-100)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField]
        private GameConfig config;

        [SerializeField]
        private NpcArchetypeTable archetypes;

        [Tooltip("0 picks a new seed every play. Set one to replay a bug.")]
        [SerializeField]
        private int seed;

        [Tooltip(
            "The Game scene is loaded from the main menu, so a run normally starts right away."
        )]
        [SerializeField]
        private bool startRunOnStart = true;

        public GameConfig Config => config;
        public GameEvents Events { get; private set; }
        public DispatchService Dispatch { get; private set; }
        public DayController Days { get; private set; }
        public StatTokenService StatTokens { get; private set; }
        public GameFlowController Flow { get; private set; }

        private void Awake()
        {
            var rng = seed != 0 ? new SeededRandom(seed) : new SeededRandom();
            Debug.Log($"Vampire Service seed: {rng.Seed}");

            Events = new GameEvents();

            var resolver = new CombatResolver(config);
            var spawner = new NpcSpawner(archetypes, config, rng);

            Dispatch = new DispatchService(resolver, config, Events);
            Days = new DayController(config, spawner, Dispatch, new DayEvaluator(config), Events);
            StatTokens = new StatTokenService(Events);
            Flow = new GameFlowController(config, Days, new EndingEvaluator(config), Events);
        }

        private void Start()
        {
            if (startRunOnStart)
            {
                Flow.StartNewRun();
            }
        }
    }
}
