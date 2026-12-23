using UnityEngine;
namespace MoriTeaV8
{
    [DisallowMultipleComponent, RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public sealed class MoriPlayer : MonoBehaviour
    {
        [Tooltip("Tracked camera. The capsule follows its horizontal movement in room-scale VR.")]
        public Transform head;
        CapsuleCollider body;
        public CapsuleCollider Body { get { if (!body) body=GetComponent<CapsuleCollider>(); return body; } }
        void Reset()
        {
            gameObject.tag="Player";
            var rb=GetComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;
            Body.radius=.085f;Body.height=1.64f;Body.isTrigger=false;Body.center=new Vector3(0,.87f,0);
        }
        void Awake()
        {
            if(!CompareTag("Player"))Debug.LogError("Mori player body needs the Player tag.",this);
        }
        void FixedUpdate()
        {
            if(!head)return;
            Vector3 local=transform.InverseTransformPoint(head.position);
            Body.center=new Vector3(local.x,.87f,local.z);
        }
    }
}
