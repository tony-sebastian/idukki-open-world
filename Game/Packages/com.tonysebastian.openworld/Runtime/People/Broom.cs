using UnityEngine;

namespace OpenWorld.People
{
    /// <summary>A long broom in both hands of somebody who sweeps: it lies along the line from the upper hand to the lower, and its ribs reach the ground. Its
    /// model hangs from the lower hand.</summary>
    public sealed class Broom : MonoBehaviour
    {
        const float Thick = 0.013f; // the bundle where he holds it, and its stick
        const float Reach = 0.80f; // from the lower hand to the tips of the ribs

        [SerializeField]
        Animator _whose;

        [SerializeField]
        Person _person;
        HandGrip _left;
        HandGrip _right;
        Renderer _look;

        public void Configure(Animator whose, Person person)
        {
            _whose = whose;
            _person = person;
        }

        void LateUpdate()
        {
            if (!_whose || !_person)
            {
                return;
            }

            if (!_look)
            {
                _look = GetComponent<Renderer>();
                _left = new HandGrip(_whose, false);
                _right = new HandGrip(_whose, true);
            }
            if (_person.Dead || _person.Does != Person.Habit.Sweep)
            {
                Destroy(gameObject);
                return;
            } // dropped, and gone
            _look.enabled = _person.Shown && !_person.Attending;
            if (!_look.enabled || _whose.cullingMode != AnimatorCullingMode.AlwaysAnimate && !_look.isVisible)
            {
                return;
            }

            _left.HoldOnTo(Thick, 1f);
            _right.HoldOnTo(Thick, 1f);
            Vector3 a = _left.InTheFist;
            Vector3 b = _right.InTheFist;
            Vector3 up = a.y > b.y ? a : b;
            Vector3 low = a.y > b.y ? b : a;
            Vector3 way = low - up;
            if (way.sqrMagnitude < 0.01f)
            {
                return;
            }

            way.Normalize();
            if (way.y > -0.35f)
            {
                way = new Vector3(way.x, -0.35f, way.z).normalized;
            }

            float floor = _person.transform.position.y + 0.01f;
            float far = Mathf.Clamp((floor - low.y) / way.y, 0.45f, 1.05f);
            transform.SetPositionAndRotation(
                low + way * (far - Reach),
                Quaternion.FromToRotation(Vector3.down, way) * Quaternion.Euler(0f, _person.transform.eulerAngles.y, 0f)
            );
        }
    }
}
