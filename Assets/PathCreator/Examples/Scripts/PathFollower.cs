﻿﻿﻿﻿using UnityEngine;

namespace PathCreation.Examples
{
    // Moves along a path at constant speed.
    // Depending on the end of path instruction, will either loop, reverse, or stop at the end of the path.
    public class PathFollower : MonoBehaviour
    {
        public PathCreator pathCreator;
        public EndOfPathInstruction endOfPathInstruction;
        public float speed = 5;
        [Tooltip("The starting distance along the path.")]
        private float startDistance = 0;
        float distanceTravelled;

        void Start()
        {
            if (pathCreator != null)
            {
                // Subscribed to the pathUpdated event so that we're notified if the path changes during the game
                pathCreator.pathUpdated += OnPathChanged;

                // Set the starting distance and move to the correct position/rotation immediately
                distanceTravelled = startDistance;

                if (endOfPathInstruction == EndOfPathInstruction.Stop && distanceTravelled > pathCreator.path.length)
                {
                    Debug.LogWarning($"PathFollower: Start Distance ({startDistance}) is greater than path length ({pathCreator.path.length}) with 'Stop' instruction. Object will start at the end of the path.", gameObject);
                }

                var instruction = (distanceTravelled < 0) ? EndOfPathInstruction.Stop : endOfPathInstruction;
                transform.position = pathCreator.path.GetPointAtDistance(distanceTravelled, instruction);
                transform.rotation = pathCreator.path.GetRotationAtDistance(distanceTravelled, instruction);
            }
        }

        // OnValidate is called in the editor when a value is changed in the inspector
        void OnValidate()
        {
            // Only update if the game is running to allow runtime tweaking
            if (Application.isPlaying && pathCreator != null)
            {
                SetDistance(startDistance);
            }
        }

        // If the path changes during the game, update the distance travelled so that the follower's position on the new path
        // is as close as possible to its position on the old path
        void OnPathChanged()
        {
            distanceTravelled = pathCreator.path.GetClosestDistanceAlongPath(transform.position);
        }

        public void SetDistance(float distance)
        {
            startDistance = distance;
            distanceTravelled = distance;

            if (pathCreator != null)
            {
                var instruction = (distanceTravelled < 0) ? EndOfPathInstruction.Stop : endOfPathInstruction;
                transform.position = pathCreator.path.GetPointAtDistance(distanceTravelled, instruction);
                transform.rotation = pathCreator.path.GetRotationAtDistance(distanceTravelled, instruction);
            }
        }

        public void MoveAtDistance(float distance)
        {
            distanceTravelled = distance;

            var instruction = EndOfPathInstruction.Loop;
            transform.position = pathCreator.path.GetPointAtDistance(distanceTravelled, instruction);
            transform.rotation = pathCreator.path.GetRotationAtDistance(distanceTravelled, instruction);
        }

    }
}