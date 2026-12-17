using System;
using UnityEngine;

[Serializable]
public class DialogueSlide
{
    public string speakerName;
    [TextArea(2, 4)] public string text;
    public Sprite portrait;
}