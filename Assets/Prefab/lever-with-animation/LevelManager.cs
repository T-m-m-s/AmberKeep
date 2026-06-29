using System.Collections.Generic;
using UnityEngine;

public class LevelLeverManager : MonoBehaviour
{
    [SerializeField] private List<LeverInteractable> levers = new();
    [SerializeField] private BossDoorController bossDoor;

    private int activatedCount;

    private void Start()
{
    RefreshState();
}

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

        TopRightPopupUI.Instance?.Show(
            "Lever Activated",
            $"Levers: {activatedCount}/{levers.Count}",
            null,
            5f
        );

        if (activatedCount >= levers.Count)
        {
            bossDoor.UnlockAndOpen();

            TopRightPopupUI.Instance?.Show(
                "Boss Door Unlocked",
                "All levers activated",
                null,
                5f
            );
        }
    }

private void RefreshState()
{
    activatedCount = 0;

    foreach (var lever in levers)
    {
        if (lever != null && lever.IsActivated)
            activatedCount++;
    }

    if (activatedCount >= levers.Count && bossDoor != null)
        bossDoor.UnlockAndOpen();
}

    public int ActivatedCount => activatedCount;
    public int TotalLevers => levers.Count;
}
