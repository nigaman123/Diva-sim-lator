using UnityEngine;

// Oyuncu yaşam döngüsü ve oyun durum bileşeni.
// Menü açıkken BickinMenu bu bileşeni durdurur; hareket kontrolcüsüne dokunulmaz.
public sealed class BickinOyun : MonoBehaviour
{
    public bool OyunAktif { get; private set; }
    void OnEnable() { OyunAktif = true; }
    void OnDisable() { OyunAktif = false; }
}
