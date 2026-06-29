using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class StorySlide
{
    public Sprite image;

    [TextArea(2, 5)]
    public string caption;
}

[CreateAssetMenu(fileName = "StorySequenceData", menuName = "Amber Keep/Story Sequence")]
public class StorySequenceData : ScriptableObject
{
    public List<StorySlide> slides = new();
    public string lastButtonLabel = "Continue";
}
