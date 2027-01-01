using System.Collections.Generic;
using ProjectZ.Core;
using ProjectZ.Core.Lan;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>The two bows of a bear trap. They snap shut around a leg, and go apart again as somebody pulls at them.</summary>
    public sealed class TrapJaws : MonoBehaviour
    {
        // Nearly upright, so that the leg still fits between them.
        private const float ShutDegrees = 74f;
        private const float HingeHeight = 0.05f;
        private const float DegreesPerSecond = 900f;

        private readonly List<(Transform Part, Vector3 Place, Quaternion Turn, float Side)> parts = new List<(Transform, Vector3, Quaternion, float)>();
        private PlayerCharacter caught;
        private float shut;

        private void Awake()
        {
            foreach (Transform part in transform)
            {
                if (part.name != "Bow" && part.name != "Tooth") continue;
                parts.Add((part, part.localPosition, part.localRotation, part.localPosition.z < 0f ? -1f : 1f));
            }

            enabled = parts.Count > 0;
        }

        private void Update()
        {
            const float near = 1.2f;
            caught = null;
            foreach (PlayerCharacter player in PlayerCharacter.All)
            {
                if (player.Work == PlayerWork.Freeing && (player.transform.position - transform.position).sqrMagnitude < near * near) caught = player;
            }

            float wanted = caught == null ? 0f : ShutDegrees * (1f - 0.85f * BodyMotion.TrapOpen(caught.SearchProgress));
            if (Mathf.Approximately(wanted, shut)) return;
            // A tooth points into the ring while it is open, and at the leg while it is shut.
            shut = Mathf.MoveTowards(shut, wanted, DegreesPerSecond * Time.deltaTime);
            foreach ((Transform part, Vector3 place, Quaternion turn, float side) in parts)
            {
                Quaternion swing = Quaternion.Euler(-side * shut, 0f, 0f);
                Vector3 hinge = Vector3.up * HingeHeight;
                part.localPosition = hinge + swing * (place - hinge);
                part.localRotation = swing * turn;
            }
        }
    }
}
