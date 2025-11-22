using UnityEngine;

[CreateAssetMenu(fileName = "BackgroundTheme", menuName = "SkyClimber/Background Theme")]
public class BackgroundThemeSO : ScriptableObject
{
    [Header("Identificação")]
    public string themeName = "Default";

    [Header("Fundo (para Quad)")]
    public Material backgroundMaterial; // usado pelo BackgroundManager2D (Quad)

    [Header("Sprites de Jogo")]
    public Sprite platformSprite;
    public Sprite basePlatformSprite;   // se vazio, usa o platformSprite
    public Sprite enemySprite;

    [Header("Tint opcional")]
    public Color globalTint = Color.white;

    [Header("Z-base (se for usar camadas extras de BG)")]
    public float baseZ = 0f;
    public float zStep = 0f;
}
    