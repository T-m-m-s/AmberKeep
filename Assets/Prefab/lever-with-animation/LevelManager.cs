using System.Collections.Generic;
using UnityEngine;

public class LevelLeverManager : MonoBehaviour
{
    [SerializeField] private List<LeverInteractable> levers = new();
    [SerializeField] private BossDoorController bossDoor;

    private int activatedCount;

    private void Awake()
    {
        activatedCount = 0;

        foreach (var lever in levers)
        {
            if (lever == null)
                continue;

            lever.OnLeverActivated += HandleLeverActivated;
        }
    }

    private void OnDestroy()
    {
        foreach (var lever in levers)
        {
            if (lever == null)
                continue;

            lever.OnLeverActivated -= HandleLeverActivated;
        }
    }

    private void HandleLeverActivated(LeverInteractable lever)
    {
        activatedCount++;

        if (activatedCount >= levers.Count)
            bossDoor.UnlockAndOpen();
    }

    public int ActivatedCount => activatedCount;
    public int TotalLevers => levers.Count;
}
