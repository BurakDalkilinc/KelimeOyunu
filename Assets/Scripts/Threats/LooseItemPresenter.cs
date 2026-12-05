using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tek kişilik sahnede yere düşen kapılmış eşyaları (vurulan martının bıraktığı silah/kalkan/araç) çizer.
/// Kapma kuralı <see cref="WeaponDropField"/>'dadır; burası yalnızca alan eklenince/kalkınca görüntü açar/kapar.
/// </summary>
public class LooseItemPresenter : MonoBehaviour
{
    readonly Dictionary<WeaponDrop, GameObject> views = new Dictionary<WeaponDrop, GameObject>();
    WeaponDropField field;

    public void Bind(WeaponDropField items)
    {
        if (field != null)
        {
            field.Added -= Show;
            field.Removed -= Hide;
        }
        field = items;
        if (field == null) return;
        field.Added += Show;
        field.Removed += Hide;
        foreach (WeaponDrop drop in field.Drops) Show(drop);
    }

    void OnDestroy()
    {
        if (field == null) return;
        field.Added -= Show;
        field.Removed -= Hide;
    }

    void Show(WeaponDrop drop)
    {
        if (drop == null || views.ContainsKey(drop)) return;
        var go = new GameObject("Yerdeki eşya");
        go.transform.SetParent(transform, false);
        go.AddComponent<WeaponDropView>().Initialize(drop);
        views[drop] = go;
    }

    void Hide(WeaponDrop drop)
    {
        if (drop == null || !views.TryGetValue(drop, out GameObject go)) return;
        if (go != null) Destroy(go);
        views.Remove(drop);
    }
}
