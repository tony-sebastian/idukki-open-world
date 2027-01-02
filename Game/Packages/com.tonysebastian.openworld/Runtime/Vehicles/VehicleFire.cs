using OpenWorld.Core;
using OpenWorld.Rules.Vehicles;
using UnityEngine;

namespace OpenWorld.Vehicles
{
    /// <summary>The smoke, the flames, the splinters and the blast of one vehicle, made when they are first wanted. How much of each is the rules'
    /// (SmokeAndFlames).</summary>
    public sealed class VehicleFire
    {
        readonly ParticleSystem _smoke;
        readonly ParticleSystem _flames;
        readonly ParticleSystem _blast;
        readonly ParticleSystem _shards;
        readonly Light _glow;
        readonly AudioSource _sound;

        VehicleFire(Transform root)
        {
            Root = root;
            _smoke = Part("Smoke");
            _flames = Part("Flames");
            _blast = Part("Blast");
            _shards = Part("Shards");
            _glow = root.GetComponentInChildren<Light>(true);
            _sound = root.GetComponent<AudioSource>();
        }

        public Transform Root { get; }

        /// <param name="engineAt">+1: the engine is in front, -1: at the back.</param>
        public static VehicleFire Make(GameObject prefab, Transform vehicle, float engineAt)
        {
            Transform root = Object.Instantiate(prefab, vehicle).transform;
            root.SetLocalPositionAndRotation(new Vector3(0f, 0.35f, engineAt * 1.15f), Quaternion.identity);
            return new VehicleFire(root);
        }

        public void Destroy() => Object.Destroy(Root.gameObject);

        public void Splinter(Vector3 at, float change)
        {
            _shards.transform.position = at;
            _shards.Emit(CrashSound.Shards(change));
        }

        public void Blow() => _blast.Play(true);

        public void Show(SmokeAndFlames look)
        {
            ParticleSystem.EmissionModule smoke = _smoke.emission;
            ParticleSystem.EmissionModule flames = _flames.emission;
            ParticleSystem.MainModule puff = _smoke.main;
            smoke.rateOverTime = look.Smoke;
            flames.rateOverTime = look.Flames;
            puff.startColor = new Color(look.Grey, look.Grey, look.Grey, look.Thick);
            if (look.Smokes && !_smoke.isPlaying)
            {
                _smoke.Play();
            }

            if (look.Burns && !_flames.isPlaying)
            {
                _flames.Play();
            }
        }

        public void Flicker(bool burns)
        {
            _glow.enabled = burns;
            _glow.intensity = SmokeAndFlames.Glow(Mathf.PerlinNoise(Time.time * 9f, 0.5f));
        }

        public void Crackle(bool on)
        {
            _sound.clip = on && SoundSet.Instance ? SoundSet.Instance.Pick("Fire") : null;
            if (_sound.clip)
            {
                _sound.Play();
            }
            else
            {
                _sound.Stop();
            }
        }

        ParticleSystem Part(string name) => Root.Find(name).GetComponent<ParticleSystem>();
    }
}
