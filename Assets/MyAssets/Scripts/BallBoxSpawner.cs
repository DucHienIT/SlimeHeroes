﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿using UnityEngine;
using System.Collections.Generic;
using DG.Tweening;

public class BallBoxSpawner : MonoBehaviour
{
    [Header("Queue Start Points (Front Box)")]
    public List<Transform> queueStartPoints;

    [Header("Box Prefab")]
    public GameObject ballBoxPrefab;

    [Header("Queue Settings")]
    public float ySpacing = 1.2f;
    [Header("DOTween Movement")]
    public float moveDuration = 0.35f;
    private Ease moveEase = Ease.OutSine;

    // Each queue has its own list of boxes
    private List<List<GameObject>> queues = new List<List<GameObject>>();

    public int powerUpAmount;
    public ParticleSystem powerUpParticle;

    void Start()
    {
        SpawnBoxesFromBalls();
    }

    void SpawnBoxesFromBalls()
    {
        queues.Clear();
        for (int i = 0; i < queueStartPoints.Count; i++)
            queues.Add(new List<GameObject>());

        GameObject[] balls = GameObject.FindGameObjectsWithTag("Ball");

        Dictionary<Material, int> ballCounts = new Dictionary<Material, int>();

        foreach (GameObject ball in balls)
        {
            MeshRenderer mr = ball.GetComponent<MeshRenderer>();
            if (mr == null) continue;

            Material mat = mr.sharedMaterial;
            if (mat == null) continue;

            if (!ballCounts.ContainsKey(mat))
                ballCounts[mat] = 0;

            ballCounts[mat]++;
        }

        List<Material> boxesToSpawn = new List<Material>();

        foreach (var pair in ballCounts)
        {
            int boxCount = pair.Value / 3;
            for (int i = 0; i < boxCount; i++)
                boxesToSpawn.Add(pair.Key);
        }

        Shuffle(boxesToSpawn);

        int queueIndex = 0;

        foreach (Material mat in boxesToSpawn)
        {
            SpawnBoxInQueue(queueIndex, mat);

            queueIndex++;
            if (queueIndex >= queueStartPoints.Count)
                queueIndex = 0;
        }
    }

    void SpawnBoxInQueue(int queueIndex, Material mat)
    {
        Transform startPoint = queueStartPoints[queueIndex];
        List<GameObject> queue = queues[queueIndex];

        Vector3 pos = startPoint.position;
        pos.y -= queue.Count * ySpacing;

        GameObject box = Instantiate(ballBoxPrefab, pos, startPoint.rotation);
        AssignMaterial(box, mat);

        // 🔑 Assign queueIndex to BallBox
        Box boxScript = box.GetComponent<Box>();
        boxScript.queueIndex = queueIndex;       

        queue.Add(box);
    }


    void AssignMaterial(GameObject box, Material mat)
    {
        MeshRenderer mr = box.GetComponentInChildren<MeshRenderer>();
        if (mr != null)
            mr.material = mat;
    }

    private bool isProcessingPowerUp = false;

    public void RemoveSpecificBox(int queueIndex, GameObject boxObj)
    {
        if (queueIndex < 0 || queueIndex >= queues.Count)
            return;

        List<GameObject> queue = queues[queueIndex];
        if (queue.Contains(boxObj))
        {
            queue.Remove(boxObj);
            Destroy(boxObj);
            MoveQueueForward(queueIndex);
        }
    }

    public void RemoveFrontBox(int queueIndex)
    {
        if (queueIndex < 0 || queueIndex >= queues.Count)
            return;

        List<GameObject> queue = queues[queueIndex];
        if (queue.Count == 0)
            return;

        GameObject frontBox = queue[0];
        queue.RemoveAt(0);
        Destroy(frontBox);

        MoveQueueForward(queueIndex);
    }

    void MoveQueueForward(int queueIndex)
    {
        Transform startPoint = queueStartPoints[queueIndex];
        List<GameObject> queue = queues[queueIndex];

        for (int i = 0; i < queue.Count; i++)
        {
            Vector3 targetPos = startPoint.position;
            targetPos.y -= i * ySpacing;

            DOTween.Kill(queue[i].transform);
            queue[i].transform.DOMove(targetPos, moveDuration).SetEase(moveEase);
        }
    }

    void Shuffle<T>(List<T> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            int rand = Random.Range(i, list.Count);
            (list[i], list[rand]) = (list[rand], list[i]);
        }
    }
    
    public void BringMatchingBoxesToFront()
    {
        if (isProcessingPowerUp) return;

        ConveyorHole[] holes = FindObjectsByType<ConveyorHole>(FindObjectsSortMode.None);
        bool hasFilledHole = false;
        Dictionary<Material, int> holeCounts = new Dictionary<Material, int>();

        foreach (var hole in holes)
        {
            if (hole.isFilled)
            {
                hasFilledHole = true;
                Ball b = hole.transform.GetComponentInChildren<Ball>();
                if (b)
                {
                    MeshRenderer bmr = b.GetComponent<MeshRenderer>();
                    if (bmr && bmr.sharedMaterial)
                    {
                        Material mat = bmr.sharedMaterial;
                        if (!holeCounts.ContainsKey(mat)) holeCounts[mat] = 0;
                        holeCounts[mat]++;
                    }
                }
            }
        }

        if (!hasFilledHole)
        {
            Toast.Instance.ShowToast("No balls on conveyor!");
            return;
        }

        bool canMoveAnyBox = false;
        bool hasMatchAlreadyAtFront = false;

        foreach (var pair in holeCounts)
        {
            Material targetMat = pair.Key;

            for (int qi = 0; qi < queues.Count; qi++)
            {
                List<GameObject> queue = queues[qi];
                // Check all boxes in the queue
                for (int idx = 0; idx < queue.Count; idx++)
                {
                    MeshRenderer mr = queue[idx].GetComponentInChildren<MeshRenderer>();
                    if (mr && mr.sharedMaterial == targetMat)
                    {
                        // If it's NOT the first box (idx > 0), we can move it!
                        if (idx > 0)
                        {
                            canMoveAnyBox = true;
                            goto CheckDone;
                        }
                        
                        // If it IS the first box (idx == 0), it's already at front.
                        // We mark that at least one needed box is already correctly placed.
                        hasMatchAlreadyAtFront = true;
                        
                        // We stop checking this queue because the front box blocks deeper matches
                        // from being "brought to front" effectively (or rather, this queue is already "served").
                        break;
                    }
                }
            }
        }

        CheckDone:
        if (!canMoveAnyBox)
        {
            if (hasMatchAlreadyAtFront)
            {
                 Toast.Instance.ShowToast("No box needed");
            }
            else
            {
                 Toast.Instance.ShowToast("No Box Available");
            }
            return;
        }

        if (CoinsManager.Instance.collectedCoins < powerUpAmount)
        { 
            Toast.Instance.ShowToast("Not enough coins!");
            return; 
        }

        CoinsManager.Instance.LessCoins(powerUpAmount);

        isProcessingPowerUp = true;
        GameManager gameManager = FindFirstObjectByType<GameManager>();
        gameManager.CancelRetry();

        FindFirstObjectByType<ConveyorManager>().retryCount = 0;

        Invoke(nameof(InvokeBringMatchBoxexToFront), .5f);
    }

    private void InvokeBringMatchBoxexToFront()
    {
        isProcessingPowerUp = false;
        AudioManager.Instance.Play("PowerUp");
        powerUpParticle.Play();

        ConveyorHole[] holes = FindObjectsByType<ConveyorHole>(FindObjectsSortMode.None);
        Dictionary<Material, int> holeCounts = new Dictionary<Material, int>();
        for (int i = 0; i < holes.Length; i++)
        {
            if (!holes[i].isFilled) continue;
            Ball b = holes[i].transform.GetComponentInChildren<Ball>();
            if (!b) continue;
            MeshRenderer bmr = b.GetComponent<MeshRenderer>();
            if (!bmr || !bmr.sharedMaterial) continue;
            Material mat = bmr.sharedMaterial;
            if (!holeCounts.ContainsKey(mat)) holeCounts[mat] = 0;
            holeCounts[mat]++;
        }

        HashSet<int> affectedQueues = new HashSet<int>();
        foreach (var pair in holeCounts)
        {
            // Removed the < 3 check to allow moving boxes even for single balls
            Material targetMat = pair.Key;

            int bestQueue = -1;
            int bestIndex = int.MaxValue;
            GameObject bestBox = null;

            for (int qi = 0; qi < queues.Count; qi++)
            {
                List<GameObject> queue = queues[qi];
                for (int idx = 0; idx < queue.Count; idx++)
                {
                    MeshRenderer mr = queue[idx].GetComponentInChildren<MeshRenderer>();
                    if (mr && mr.sharedMaterial == targetMat)
                    {
                        // Only consider boxes that are NOT at the front (idx > 0)
                        if (idx > 0)
                        {
                            if (idx < bestIndex)
                            {
                                bestIndex = idx;
                                bestQueue = qi;
                                bestBox = queue[idx];
                            }
                        }
                        // Stop checking this queue after finding the first match (whether at 0 or deeper)
                        break;
                    }
                }
            }

            if (bestBox != null && bestQueue >= 0 && bestIndex > 0)
            {
                List<GameObject> q = queues[bestQueue];
                q.RemoveAt(bestIndex);
                q.Insert(0, bestBox);
                affectedQueues.Add(bestQueue);
            }
        }

        foreach (int qi in affectedQueues)
        {
            Transform startPoint = queueStartPoints[qi];
            List<GameObject> queue = queues[qi];
            for (int i = 0; i < queue.Count; i++)
            {
                Vector3 targetPos = startPoint.position;
                targetPos.y -= i * ySpacing;

                DOTween.Kill(queue[i].transform);
                queue[i].transform.DOMove(targetPos, moveDuration).SetEase(moveEase);
            }
        }
    }
}