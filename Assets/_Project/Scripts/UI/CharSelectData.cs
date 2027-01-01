// CharSelectData.cs — بيانات شاشة اختيار الشخصية.
// ملف واحد لكل كلاس عشان الـ.asset يتحمّل صح.

using UnityEngine;

[CreateAssetMenu(menuName = "Awlamy/Char Select Data", fileName = "CharSelectData")]
public sealed class CharSelectData : ScriptableObject
{
    public string characterName = "فارس";
    public GameObject model;
    public Texture2D badge;
    public Texture2D[] textures;
}
