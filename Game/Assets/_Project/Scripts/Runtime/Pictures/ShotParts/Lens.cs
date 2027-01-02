using System;
using UnityEngine;

namespace Idukki.Pictures
{
    /// <summary>A camera taken out of the game's hands for a picture: put somewhere, turned to something, and given back as it was.</summary>
    sealed class Lens : IDisposable
    {
        readonly Behaviour _owner;
        readonly Camera _camera;
        readonly float _angle;

        /// <param name="owner">What moves the camera in the game; it is off meanwhile.</param>
        public Lens(Behaviour owner)
        {
            _owner = owner;
            _camera = owner.GetComponent<Camera>();
            _angle = _camera.fieldOfView;
            _owner.enabled = false;
        }

        public Vector3 At => _camera.transform.position;

        /// <summary>From one point of something to another point of it, both as it stands.</summary>
        public void Look(Transform thing, Vector3 from, Vector3 to, float angle)
        {
            _camera.transform.position = thing.TransformPoint(from);
            Look(thing.TransformPoint(to), angle);
        }

        public void Look(Vector3 to, float angle)
        {
            _camera.transform.LookAt(to);
            _camera.fieldOfView = angle;
        }

        public void Rise(float metres) => _camera.transform.position += Vector3.up * metres;

        public void Dispose()
        {
            _camera.fieldOfView = _angle;
            _owner.enabled = true;
        }
    }
}
