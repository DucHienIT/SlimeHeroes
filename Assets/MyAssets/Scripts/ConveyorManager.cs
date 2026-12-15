﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿using PathCreation;
using PathCreation.Examples;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class ConveyorManager : MonoBehaviour
{
    public float speed = 5f;
    public float spacing = 1.5f;

    public PathCreator pathCreator;
    public List<PathFollower> pathFollowers = new();
    private List<ConveyorHole> conveyorHoles = new();
    private List<Ball> balls = new();
    private List<Box> boxes = new();
    private BallBoxSpawner ballBoxSpawner;

    float headDistance;
   /* [HideInInspector]*/ public int retryCount;

    void Start()
    {
        pathFollowers.AddRange(GetComponentsInChildren<PathFollower>());
        conveyorHoles.AddRange(FindObjectsByType<ConveyorHole>(FindObjectsSortMode.None));
        balls.AddRange(FindObjectsByType<Ball>(FindObjectsSortMode.None));
        boxes.AddRange(FindObjectsByType<Box>(FindObjectsSortMode.None));
        ballBoxSpawner = FindFirstObjectByType<BallBoxSpawner>();

        InvokeRepeating(nameof(CheckBallsAndConveyorHoles), 1f, 1f);
    }

    void Update()
    {
        if (pathCreator == null) return;

        headDistance += speed * Time.deltaTime;

        float pathLength = pathCreator.path.length;

        for (int i = 0; i < pathFollowers.Count; i++)
        {
            float followerDistance = headDistance - (i * spacing);

            // 🔑 Wrap distance so short paths work
            followerDistance = Mathf.Repeat(followerDistance, pathLength);

            pathFollowers[i].MoveAtDistance(followerDistance);
        }
    }

    private void CheckBallsAndConveyorHoles()
    {
        foreach (ConveyorHole conveyorHole in conveyorHoles)
        {
            if (conveyorHole.isFilled)
            {
                if (!conveyorHole.transform.GetComponentInChildren<Ball>())
                {
                    conveyorHole.isFilled = false;
                }
            }
        }

        foreach (Ball ball in balls)
        {
            if (ball && ball.onConveyor)
            {
                if (!ball.transform.GetComponentInParent<ConveyorHole>())
                {
                    ball.onConveyor = false;
                }
            }
        }
        
        CheckNoSpaceAvailable();
    }
    
    public void CheckNoSpaceAvailable()
    {        
        if (conveyorHoles.Count == 0) return;

        bool allFilled = true;
        for (int i = 0; i < conveyorHoles.Count; i++)
        {
            if (conveyorHoles[i] == null) continue;

            if (!conveyorHoles[i].isFilled) { allFilled = false; break; }
            if (!conveyorHoles[i].transform.GetComponentInChildren<Ball>()) { allFilled = false; break; }
        }
        
        if (!allFilled)
        {
            retryCount = 0;
            return;
        }
        
        HashSet<Material> holeBallMaterials = new HashSet<Material>();
        for (int i = 0; i < conveyorHoles.Count; i++)
        {
            if (conveyorHoles[i] == null) continue;

            Ball b = conveyorHoles[i].transform.GetComponentInChildren<Ball>();
            if (b)
            {

                    holeBallMaterials.Add(b.GetComponent<MeshRenderer>().sharedMaterial);
                
            }
        }
        
        bool hasMatchingBox = false;
        
        // Find all active boxes dynamically to ensure list is up to date and includes all boxes
        Box[] allBoxes = FindObjectsByType<Box>(FindObjectsSortMode.None);
        
        if (ballBoxSpawner != null && ballBoxSpawner.queueStartPoints != null)
        {
            int queueCount = ballBoxSpawner.queueStartPoints.Count;
            for (int qi = 0; qi < queueCount; qi++)
            {
                Box frontBox = null;
                float maxY = float.NegativeInfinity;

                foreach (Box box in allBoxes)
                {
                    if (box != null && box.queueIndex == qi)
                    {
                         float y = box.transform.position.y;
                         if (y > maxY)
                         {
                             maxY = y;
                             frontBox = box;
                         }
                    }
                }

                if (frontBox != null && frontBox.ballPoints.Count > 0 && frontBox.rend != null)
                {
                    if (holeBallMaterials.Contains(frontBox.rend.sharedMaterial))
                    {
                        hasMatchingBox = true;
                        break;
                    }
                }
            }
        }
        
        
        if (!hasMatchingBox)
        {
            retryCount++;
            if (retryCount == 2)
            {
                Debug.Log("not enough space");
                FindFirstObjectByType<GameManager>().Retry();
            }
        }
        else
        {
            retryCount = 0;
        }
    }  
}