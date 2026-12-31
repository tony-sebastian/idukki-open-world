using Idukki.Core;
using Idukki.Rendering;
using Idukki.Rules.World;
using UnityEngine;

namespace Idukki.World
{
    /// <summary>
    /// The light under the weather: sun, sky and haze. The scene's own light, read once before anything is changed, is the fair day's; the hour and the cloud
    /// only take away from it.
    /// </summary>
    sealed class WeatherLight
    {
        const int SkyEvery = 4; // pictures: Unity works the sky's light out anew each time it is set

        readonly Daylight.Look _fair;
        readonly float _sunFull;
        readonly float _haze;
        Light _sun;

        public WeatherLight()
        {
            _sun = RenderSettings.sun;
            _sunFull = _sun.intensity;
            _haze = RenderSettings.fogDensity;
            _fair = new Daylight.Look
            {
                Sun = _sun.color,
                Sky = RenderSettings.ambientSkyColor,
                Horizon = RenderSettings.ambientEquatorColor,
                Ground = RenderSettings.ambientGroundColor,
                Haze = RenderSettings.fogColor,
                Strength = 1f,
                Shadow = _sun.shadowStrength,
                Thick = 1f,
                Level = 1f,
            };
        }

        /// <summary>The sunbeams in haze and after rain.</summary>
        public void Beam(Air air, float wet)
        {
            float height = _sun ? -_sun.transform.forward.y : 0f;
            AirLight.Strength = SunInTheAir.Strength(height, air, wet);
        }

        /// <param name="flash">How strongly lightning lights everything now.</param>
        /// <param name="atOnce">The sky's light too, and not only every few pictures.</param>
        public void Show(Air air, float flash, bool atOnce)
        {
            if (!_sun)
            {
                _sun = RenderSettings.sun;
            }

            Daylight.Look look = Now();
            EyesOpen.Show(Overcast.EyesOpen(air.Cloud, air.Dark, look.Level));
            _sun.intensity = _sunFull * look.Strength * Overcast.Sun(air.Cloud, air.Dark) + flash * Overcast.FlashOnTheSun;
            _sun.shadowStrength = look.Shadow * Overcast.Shadow(air.Cloud);
            _sun.color = Overcast.SunColour(look.Sun.ToRule(), air.Cloud).ToColour();
            RenderSettings.fogDensity = _haze * (look.Thick + air.Mist);
            RenderSettings.fogColor = Overcast.HazeColour(look.Haze.ToRule(), air.Cloud, air.Dark, look.Level, flash).ToColour();
            if (!atOnce && flash <= 0f && Time.frameCount % SkyEvery != 0)
            {
                return;
            }

            RenderSettings.ambientSkyColor = Sky(look.Sky, 1.15f, air, flash);
            RenderSettings.ambientEquatorColor = Sky(look.Horizon, 1.1f, air, flash);
            RenderSettings.ambientGroundColor = Sky(look.Ground, 0.9f, air, flash);
            RenderSettings.reflectionIntensity = Overcast.Reflections(air.Cloud, air.Dark);
        }

        Daylight.Look Now()
        {
            Daylight day = Daylight.Instance;
            if (!day)
            {
                return _fair;
            }

            Daylight.Look look = Daylight.LookAt(day.Hour, _fair);
            look.Strength *= day.Reaches;
            return look;
        }

        static Color Sky(Color fair, float keep, Air air, float flash)
        {
            return Overcast.SkyColour(fair.ToRule(), keep, air.Cloud, air.Dark, flash).ToColour();
        }
    }
}
