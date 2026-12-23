using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace MoriTeaV8
{
    public enum TeaStation { CupM, CupL, MilkTea, Pearls, MangoJelly, StrawberryBoba, Ice, Shaker, Sealer, Delivery }

    [RequireComponent(typeof(BoxCollider)), DisallowMultipleComponent]
    public sealed class MoriZone : MonoBehaviour
    {
        public TeaStation id;
        public Renderer equipment;
        public GameObject marker;
        public UnityEvent onEnter = new UnityEvent();
        public UnityEvent onUse = new UnityEvent();
        public UnityEvent onExit = new UnityEvent();
        public bool IsCurrent { get; private set; }
        public string StationTag { get { return "Mori_" + id + "Zone"; } }
        readonly HashSet<Collider> contacts = new HashSet<Collider>();
        BoxCollider area;
        MaterialPropertyBlock accent;
        MoriShop shop;

        void Reset() { GetComponent<BoxCollider>().isTrigger = true; }
        void Awake()
        {
            area = GetComponent<BoxCollider>();
            shop = GetComponentInParent<MoriShop>();
            if (marker) marker.SetActive(false);
            if (!area.isTrigger) Debug.LogError("Enable Is Trigger on " + name, this);
        }

        // Ignore handheld props and controller triggers. Child body colliders
        // can use the tag of their owning rigidbody or tagged player ancestor.
        public static Transform TaggedOwner(Collider hit)
        {
            if (!hit || !hit.enabled || !hit.gameObject.activeInHierarchy || hit.isTrigger) return null;
            Transform node = hit.transform;
            while (node)
            {
                if (node.CompareTag("Player")) return node;
                node = node.parent;
            }
            return null;
        }
        bool Accept(Collider hit)
        {
            Transform owner = TaggedOwner(hit);
            if (!owner) return false;
            if (shop && shop.playerBody && hit != shop.playerBody) return false;
            var body = owner.GetComponent<MoriPlayer>();
            return !body || body.Body == hit;
        }
        void OnTriggerEnter(Collider other)
        {
            if (!isActiveAndEnabled || !Accept(other)) return;
            if (contacts.Add(other) && shop) shop.Refresh();
        }
        void OnTriggerStay(Collider other)
        {
            if (!isActiveAndEnabled) return;
            if (!contacts.Contains(other)) OnTriggerEnter(other);
        }
        void OnTriggerExit(Collider other)
        {
            if (contacts.Remove(other) && shop) shop.Refresh();
        }
        // Only a body's center inside the actual trigger can interact. Crossing
        // the boundary with a hand or the rim of a capsule is insufficient.
        public float DistanceSquared()
        {
            if (!isActiveAndEnabled || !area || !area.enabled || !area.isTrigger) return float.PositiveInfinity;
            float nearest = float.PositiveInfinity;
            foreach (Collider hit in contacts)
            {
                if (!Accept(hit)) continue;
                Vector3 center;
                var capsule = hit as CapsuleCollider;
                if (capsule) center = capsule.transform.TransformPoint(capsule.center);
                else center = hit.bounds.center;
                Vector3 p = transform.InverseTransformPoint(center) - area.center;
                Vector3 half = area.size * .5f;
                if (Mathf.Abs(p.x) > half.x || Mathf.Abs(p.z) > half.z || Mathf.Abs(p.y) > half.y) continue;
                nearest = Mathf.Min(nearest, p.sqrMagnitude);
            }
            return nearest;
        }
        public void Select(bool active)
        {
            if (IsCurrent == active) return;
            IsCurrent = active;
            if (marker) marker.SetActive(active);
            if (equipment)
            {
                if (accent == null) accent = new MaterialPropertyBlock();
                equipment.GetPropertyBlock(accent);
                accent.SetFloat("_Focus", active ? 1f : 0f);
                equipment.SetPropertyBlock(accent);
            }
            if (active) onEnter.Invoke(); else onExit.Invoke();
        }
        public void Use() { if (shop) shop.TryUse(this); }
        void OnDisable() { contacts.Clear(); Select(false); }
        void OnDrawGizmos()
        {
            BoxCollider b = GetComponent<BoxCollider>();
            if (!b) return;
            var matrix = Gizmos.matrix; var color = Gizmos.color;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = IsCurrent ? new Color(1,.61f,.16f,.27f) : new Color(.08f,.76f,.48f,.09f);
            Gizmos.DrawCube(b.center,b.size);
            Gizmos.color = IsCurrent ? Color.yellow : new Color(.03f,.7f,.41f,.87f);
            Gizmos.DrawWireCube(b.center,b.size);
            Gizmos.matrix = matrix; Gizmos.color = color;
        }
    }
}
