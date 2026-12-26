using UnityEngine;

// Esnaf noktalarına ileride dükkân arayüzü bağlamak için kullanılan güvenli etkileşim bileşeni.
[RequireComponent(typeof(Collider))]
public sealed class BickinDukkan : MonoBehaviour
{
    [SerializeField] string dukkanAdi = "Bakkal";
    public string DukkanAdi => dukkanAdi;
    public void Kur(string ad) { dukkanAdi = ad; }
}
