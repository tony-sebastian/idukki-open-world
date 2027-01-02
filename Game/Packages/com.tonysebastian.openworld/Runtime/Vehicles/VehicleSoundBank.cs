using UnityEngine;

namespace OpenWorld.Vehicles
{
    /// <summary>The recordings one kind of vehicle plays, prepared by Tools/audio/make_vehicle_sounds.py. Shared by every vehicle of that kind.</summary>
    public sealed class VehicleSoundBank : ScriptableObject
    {
        [System.Serializable]
        public struct EngineLoop
        {
            public AudioClip Clip;
            public float Note;
        }

        public EngineLoop[] Pulling;
        public EngineLoop[] Coasting;
        public AudioClip Tyres;
        public AudioClip Gravel;
        public AudioClip Mud;
        public AudioClip Rattle;
        public AudioClip Horn;
        public AudioClip Start;
        public AudioClip Stop;
        public AudioClip Lever;
        public float StartFiresAt;
        public float IdleRpm = 850f;
        public float IdleNote = 45f;
        public float NoteRise = 0.75f;
        public float RevRange = 2000f;

        VehicleSoundSampler.Bank _loaded;

        /// <summary>The samples, read out of the clips once and then shared.</summary>
        public VehicleSoundSampler.Bank Load()
        {
            if (_loaded != null)
            {
                return _loaded;
            }

            return _loaded = new VehicleSoundSampler.Bank
            {
                SampleRate = Tyres.frequency,
                Pulling = Loops(Pulling),
                Coasting = Loops(Coasting),
                Tyres = Samples(Tyres),
                Gravel = Gravel ? Samples(Gravel) : null,
                Mud = Mud ? Samples(Mud) : null,
                Rattle = Samples(Rattle),
                Horn = Samples(Horn),
                Start = Samples(Start),
                Stop = Samples(Stop),
                Lever = Samples(Lever),
                StartFiresAt = StartFiresAt,
                IdleRpm = IdleRpm,
                IdleNote = IdleNote,
                NoteRise = NoteRise,
                RevRange = RevRange,
            };
        }

        static VehicleSoundSampler.Loop[] Loops(EngineLoop[] from)
        {
            var to = new VehicleSoundSampler.Loop[from.Length];
            for (int i = 0; i < to.Length; i++)
            {
                to[i] = new VehicleSoundSampler.Loop { Data = Samples(from[i].Clip), Note = from[i].Note };
            }

            return to;
        }

        static float[] Samples(AudioClip clip)
        {
            var data = new float[clip.samples * clip.channels];
            if (!clip.GetData(data, 0))
            {
                Debug.LogError("Cannot read " + clip.name + ": it must be Decompress On Load");
            }

            return data;
        }
    }
}
