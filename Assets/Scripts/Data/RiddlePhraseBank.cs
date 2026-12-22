using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VampireService.Core;
using VampireService.Data.Enums;

namespace VampireService.Data
{
    [CreateAssetMenu(
        menuName = "Vampire Service/Riddle Phrase Bank",
        fileName = "RiddlePhraseBank"
    )]
    public sealed class RiddlePhraseBank : ScriptableObject
    {
        [Serializable]
        private struct PlacePhrases
        {
            public District district;
            public TimeOfDay time;
            public string[] phrases;
        }

        [Serializable]
        private struct EmotionPhrases
        {
            public Emotion emotion;
            public string[] phrases;
        }

        [Serializable]
        private struct BloodTypePhrases
        {
            public BloodType bloodType;
            public string[] phrases;
        }

        [SerializeField]
        private PlacePhrases[] places = Array.Empty<PlacePhrases>();

        [SerializeField]
        private EmotionPhrases[] emotions = Array.Empty<EmotionPhrases>();

        [SerializeField]
        private BloodTypePhrases[] bloodTypes = Array.Empty<BloodTypePhrases>();

        [SerializeField, TextArea]
        private string lineTemplate = "{amount} of {place}, {emotion}, {bloodType}, {career}.";

        public string LineTemplate => lineTemplate;

        public string PickPlacePhrase(District district, TimeOfDay time, IRandom rng)
        {
            var options = PlacePhrasesFor(district, time);
            return Pick(options, rng, $"{time} {district}");
        }

        public string PickEmotionPhrase(Emotion emotion, IRandom rng)
        {
            var options = EmotionPhrasesFor(emotion);
            return Pick(options, rng, $"Emotion {emotion}");
        }

        public string PickBloodTypePhrase(BloodType type, IRandom rng)
        {
            var options = BloodTypePhrasesFor(type);
            return Pick(options, rng, $"Blood type {type}");
        }

        private string[] PlacePhrasesFor(District district, TimeOfDay time)
        {
            return (places ?? Array.Empty<PlacePhrases>())
                .Where(p => p.district == district && p.time == time)
                .SelectMany(p => p.phrases ?? Array.Empty<string>())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToArray();
        }

        private string[] EmotionPhrasesFor(Emotion emotion)
        {
            return (emotions ?? Array.Empty<EmotionPhrases>())
                .Where(p => p.emotion == emotion)
                .SelectMany(p => p.phrases ?? Array.Empty<string>())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToArray();
        }

        private string[] BloodTypePhrasesFor(BloodType type)
        {
            return (bloodTypes ?? Array.Empty<BloodTypePhrases>())
                .Where(p => p.bloodType == type)
                .SelectMany(p => p.phrases ?? Array.Empty<string>())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToArray();
        }

        private string Pick(string[] options, IRandom rng, string label)
        {
            if (options.Length == 0)
            {
                throw new InvalidOperationException($"{name}: {label} has no phrases.");
            }

            return rng.Pick(options);
        }

        internal List<string> Validate()
        {
            var problems = new List<string>();

            foreach (TimeOfDay time in Enum.GetValues(typeof(TimeOfDay)))
            {
                foreach (District district in Enum.GetValues(typeof(District)))
                {
                    if (PlacePhrasesFor(district, time).Length == 0)
                    {
                        problems.Add($"{time} {district} has no phrases.");
                    }
                }
            }

            foreach (Emotion emotion in Enum.GetValues(typeof(Emotion)))
            {
                if (EmotionPhrasesFor(emotion).Length == 0)
                {
                    problems.Add($"Emotion {emotion} has no phrases.");
                }
            }

            foreach (BloodType type in Enum.GetValues(typeof(BloodType)))
            {
                if (BloodTypePhrasesFor(type).Length == 0)
                {
                    problems.Add($"Blood type {type} has no phrases.");
                }
            }

            if (string.IsNullOrWhiteSpace(lineTemplate))
            {
                problems.Add("Line template is empty.");
            }

            return problems;
        }

        private void OnValidate()
        {
            ValidationLog.Report(this, Validate());
        }

        internal static RiddlePhraseBank CreateForTests()
        {
            var bank = CreateInstance<RiddlePhraseBank>();
            bank.name = "Test Phrase Bank";
            return bank;
        }

        internal RiddlePhraseBank WithPlace(
            District district,
            TimeOfDay time,
            params string[] phrases
        )
        {
            places = Append(
                places,
                new PlacePhrases
                {
                    district = district,
                    time = time,
                    phrases = phrases,
                }
            );
            return this;
        }

        internal RiddlePhraseBank WithEmotion(Emotion emotion, params string[] phrases)
        {
            emotions = Append(
                emotions,
                new EmotionPhrases { emotion = emotion, phrases = phrases }
            );
            return this;
        }

        internal RiddlePhraseBank WithBloodType(BloodType type, params string[] phrases)
        {
            bloodTypes = Append(
                bloodTypes,
                new BloodTypePhrases { bloodType = type, phrases = phrases }
            );
            return this;
        }

        private static T[] Append<T>(T[] array, T item)
        {
            var list = new List<T>(array ?? Array.Empty<T>()) { item };
            return list.ToArray();
        }
    }
}
