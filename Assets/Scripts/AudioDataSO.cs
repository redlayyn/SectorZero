using System;
using System.Collections.Generic;
using UnityEngine;

public enum AudioContentType
{
    Dangerous,
    Friendly,
    Neutral
}

[Serializable]
public class AudioItem
{
    public AudioClip clip;
    [Range(0f, 1f)]
    public float volume = 1f;
}

[CreateAssetMenu(fileName = "NewAudioData", menuName = "Practice/Audio Data SO")]
public class AudioDataSO : ScriptableObject
{
    [Header("Уникальный идентификатор")]
    public string id;

    [Header("Тип аудиоконтента")]
    public AudioContentType contentType = AudioContentType.Neutral;

    [Header("Списки аудио по типам")]
    public List<AudioItem> dangerousList = new List<AudioItem>();
    public List<AudioItem> friendlyList = new List<AudioItem>();
    public List<AudioItem> neutralList = new List<AudioItem>();

    [Header("Большое текстовое поле")]
    [TextArea(5, 15)]
    public string descriptionText;
}
