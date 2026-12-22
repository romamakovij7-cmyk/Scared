using UnityEngine;

public class AdvancedMaterialSwitcher : MonoBehaviour
{
    [Header("Component Reference")]
    public Renderer objectRenderer;

    [Header("Materials List")]
    public Material[] materials; // —юди можна перет€гнути ск≥льки завгодно матер≥ал≥в

    private int currentIndex = 0;

    void Update()
    {
        // ѕеремикаЇмос€ при натисканн≥ проб≥лу
        if (Input.GetKeyDown(KeyCode.Space))
        {
            SwitchMaterial();
        }
    }

    void SwitchMaterial()
    {
        // якщо список порожн≥й, н≥чого не робимо
        if (materials == null || materials.Length == 0) return;

        // «б≥льшуЇмо ≥ндекс на 1, а €кщо д≥йшли до к≥нц€ Ч повертаЇмос€ на 0 (завд€ки % materials.Length)
        currentIndex = (currentIndex + 1) % materials.Length;

        // «астосовуЇмо матер≥ал
        objectRenderer.material = materials[currentIndex];
    }
} 