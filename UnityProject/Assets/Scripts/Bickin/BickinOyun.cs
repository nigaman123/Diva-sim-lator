using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class BickinOyun : MonoBehaviour
{
    readonly List<Transform> esnaflar = new List<Transform>();
    readonly List<Transform> gezenNpc = new List<Transform>();
    Animation legacyAnimation;
    public IReadOnlyList<Transform> Esnaflar => esnaflar;
    public IReadOnlyList<Transform> GezenNpc => gezenNpc;

    void OnEnable() { Debug.Log("BickinOyun OnEnable: aktif."); }
    void OnDisable() { Debug.Log("BickinOyun OnDisable: pasif."); }

    void Awake()
    {
        legacyAnimation = GetComponentInChildren<Animation>(true);
        Tara();
    }

    public void Tara()
    {
        esnaflar.Clear();
        gezenNpc.Clear();
        foreach (Transform t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (!t || t == transform || t.IsChildOf(transform)) continue;
            int a = t.GetComponentsInChildren<Animator>(true).Length;
            if (a > 1 || !t.GetComponentInChildren<Renderer>()) continue;
            string ad = t.name;
            if (ad.IndexOf("Esnaf", StringComparison.OrdinalIgnoreCase) >= 0)
                esnaflar.Add(t);
            else if (ad.IndexOf("NPC", StringComparison.OrdinalIgnoreCase) >= 0)
                gezenNpc.Add(t);
        }
        Debug.Log("BickinOyun Tara: esnaf=" + esnaflar.Count + ", gezenNPC=" + gezenNpc.Count);
    }

    public void Konus() { OynatLegacy("talk", "idle"); }
    public void YumrukAnimasyonu() { OynatLegacy("punch", "idle"); }
    public void ZiplamaAnimasyonu() { OynatLegacy("jump", "idle"); }

    public void HareketAnimasyonu(string durum)
    {
        if (legacyAnimation == null) legacyAnimation = GetComponentInChildren<Animation>(true);
        if (legacyAnimation != null && legacyAnimation[durum] != null &&
            !legacyAnimation.IsPlaying(durum))
            legacyAnimation.CrossFade(durum, 0.12f);
    }

    void OynatLegacy(string asil, string yedek)
    {
        if (legacyAnimation == null) legacyAnimation = GetComponentInChildren<Animation>(true);
        if (legacyAnimation == null) return;
        if (legacyAnimation[asil] != null) legacyAnimation.CrossFade(asil, 0.08f);
        else if (legacyAnimation[yedek] != null) legacyAnimation.CrossFade(yedek, 0.1f);
    }
}
