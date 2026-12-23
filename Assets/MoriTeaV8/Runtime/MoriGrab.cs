using UnityEngine;
#if ENABLE_VR || ENABLE_XR_MODULE || UNITY_2022_3_OR_NEWER
using UnityEngine.XR;
#endif
#if MORI_XR_HANDS
using UnityEngine.XR.Hands;
using System.Collections.Generic;
#endif
namespace MoriTeaV8
{
    // A single owner holds the cup. Controller and pinch positions stay in
    // tracking space for scoring. World poses are used only to draw the cup.
    [DisallowMultipleComponent,RequireComponent(typeof(MoriShop))]
    public sealed class MoriGrab : MonoBehaviour
    {
        public Transform head;
        [Tooltip("Maximum distance in metres from the grip to the shaker centre.")]
        public float grabRadius=.225f;
        public bool showGripPoints=true;
        public bool Held {get {return owner>=0;}}
        public bool Near {get;private set;}
        public int Owner {get {return owner;}}
        public const int Mouse=4;
        MoriShop shop;
        Transform vessel;
        Vector3 rest;
        Quaternion home,relative;
        int owner=-1;
        bool blocked;
        float mouseY,mouseTilt;
        readonly bool[] pressed=new bool[4];
        readonly GameObject[] dots=new GameObject[2];
        MaterialPropertyBlock tint;
        void Awake(){
            shop=GetComponent<MoriShop>();
            vessel=shop.shakerVessel;
            if(vessel){rest=vessel.localPosition;home=vessel.localRotation;}
        }
        // This API can also be used with an existing hand rig. Pass the same
        // hand ID through the gesture, plus a pose before locomotion is applied.
        public bool BeginGrab(int id,Vector3 raw,Vector3 world,Quaternion rotation,double now){
            if(Held || id<0 || !isActiveAndEnabled || !vessel || !shop || !shop.AtShaker)return false;
            if(!((world-vessel.position).sqrMagnitude<=grabRadius*grabRadius))return false;
            if(!shop.StartGrab(raw,now))return false;
            owner=id;mouseY=raw.y;mouseTilt=0;
            relative=Quaternion.Inverse(rotation)*vessel.rotation;
            vessel.position=world;
            return true;
        }
        public void MoveGrab(int id,Vector3 raw,Vector3 world,Quaternion rotation,double now){
            if(!Held || owner!=id)return;
            if(!shop || !vessel || !shop.AtShaker || !(raw.sqrMagnitude<1000000f) ||
               !(world.sqrMagnitude<float.PositiveInfinity)){Drop();return;}
            vessel.position=world;vessel.rotation=rotation*relative;
            if(id==Mouse){
                float tilt=Mathf.Clamp((raw.y-mouseY)*650f,-26f,26f);
                mouseY=raw.y;
                mouseTilt=Mathf.Lerp(mouseTilt,tilt,1-Mathf.Exp(-18*Time.deltaTime));
                vessel.rotation*=Quaternion.Euler(0,0,mouseTilt);
            }
            if(!shop.Cycle.Finished)shop.MoveGrab(raw,now);
        }
        public void EndGrab(int id){if(owner==id)Drop();}
        public void Drop(){
            if(!Held)return;
            owner=-1;
            if(vessel){vessel.localPosition=rest;vessel.localRotation=home;}
            if(shop)shop.Cycle.Release();
        }
        void HidePoints(){
            for(int i=0;i<dots.Length;i++)if(dots[i])dots[i].SetActive(false);
        }
        void OnDisable(){Drop();HidePoints();}
        void OnApplicationFocus(bool focused){blocked=!focused;if(blocked){Drop();HidePoints();}}
        void OnApplicationPause(bool pause){if(pause)Drop();}
#if ENABLE_VR || ENABLE_XR_MODULE || UNITY_2022_3_OR_NEWER
        // Small contact points make grabbing possible even without controller art.
        void Point(int side,Vector3 p,bool near){
            if(!showGripPoints)return;
            if(!dots[side]){
                var dot=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                dot.name=side==0?"Left grip":"Right grip";
                dot.transform.SetParent(transform,false);
                var col=dot.GetComponent<Collider>();col.enabled=false;Destroy(col);
                dot.GetComponent<Renderer>().sharedMaterial=vessel.GetComponent<Renderer>().sharedMaterial;
                dots[side]=dot;tint=new MaterialPropertyBlock();
            }
            var go=dots[side];
            go.transform.position=p;
            go.transform.localScale=Vector3.one*(near?.036f:.024f);
            tint.SetColor("_Tint",near?new Color(.2f,1,.59f):new Color(1,.64f,.1f));
            go.GetComponent<Renderer>().SetPropertyBlock(tint);
            go.SetActive(!Held);
        }
        static bool Tracked(InputDevice device,out Vector3 p,out Quaternion q){
            p=Vector3.zero;q=Quaternion.identity;
            bool tracked;
            InputTrackingState state;
            if(!device.isValid || (device.TryGetFeatureValue(CommonUsages.isTracked,out tracked)&&!tracked))return false;
            if(device.TryGetFeatureValue(CommonUsages.trackingState,out state) &&
              (state&InputTrackingState.Position)==0)return false;
            return device.TryGetFeatureValue(CommonUsages.devicePosition,out p) &&
                   device.TryGetFeatureValue(CommonUsages.deviceRotation,out q);
        }
#if MORI_XR_HANDS
        readonly List<XRHandSubsystem> systems=new List<XRHandSubsystem>();
        XRHandSubsystem hands;
        bool Pinch(int side,out Vector3 p,out Quaternion q,out bool grip){
            p=Vector3.zero;q=Quaternion.identity;grip=false;
            if(hands==null || !hands.running){
                systems.Clear();SubsystemManager.GetSubsystems(systems);
                hands=null;
                foreach(var candidate in systems)if(candidate.running){hands=candidate;break;}
            }
            if(hands==null)return false;
            var hand=side==0?hands.leftHand:hands.rightHand;
            Pose thumb,index,palm;
            if(!hand.isTracked ||
               !hand.GetJoint(XRHandJointID.ThumbTip).TryGetPose(out thumb) ||
               !hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out index) ||
               !hand.GetJoint(XRHandJointID.Palm).TryGetPose(out palm))return false;
            p=(thumb.position+index.position)*.5f;q=palm.rotation;
            float threshold=pressed[2+side]?.043f:.026f;
            grip=(thumb.position-index.position).sqrMagnitude<threshold*threshold;
            return true;
        }
#endif
        // Used by the demo for a tap at non-shaker stations with bare hands.
        public bool PinchDown {get;private set;}
        public bool MenuPinch {get;private set;}
        void LateUpdate(){
            MenuPinch=PinchDown=false;Near=false;
            if(owner>=5){HidePoints();return;}
            if(!shop || !vessel || blocked || !XRSettings.isDeviceActive){
                if(owner>=0 && owner<4)Drop();
                HidePoints();return;
            }
            if(!head && Camera.main)head=Camera.main.transform;
            Vector3 hp;Quaternion hq;
            if(!head || !Tracked(InputDevices.GetDeviceAtXRNode(XRNode.Head),out hp,out hq)){
                Drop();HidePoints();return;
            }
            shop.Refresh();
            Quaternion origin=head.rotation*Quaternion.Inverse(hq);
            double now=Time.realtimeSinceStartupAsDouble;
            int oldOwner=owner;
            bool ownerTracked=false;
            for(int side=0;side<2;side++){
                if(dots[side])dots[side].SetActive(false);
                var device=InputDevices.GetDeviceAtXRNode(side==0?XRNode.LeftHand:XRNode.RightHand);
                Vector3 p;Quaternion q;
                bool grip=false;
                float amount;
                bool valid=Tracked(device,out p,out q);
                if(valid && device.TryGetFeatureValue(CommonUsages.grip,out amount))
                    grip=amount>(pressed[side]?.37f:.65f);
                else if(valid)valid=device.TryGetFeatureValue(CommonUsages.gripButton,out grip);
                int id=side;
#if MORI_XR_HANDS
                Vector3 finger;Quaternion palm;bool pinch;
                bool hasHand=Pinch(side,out finger,out palm,out pinch);
                if(hasHand && (owner==side+2 || (!valid || (!grip && owner<0 && pinch)))){
                    id=2+side;p=finger;q=palm;grip=pinch;valid=true;
                }
#endif
                if(!valid){pressed[side]=pressed[side+2]=false;continue;}
                bool edge=grip&&!pressed[id];
                pressed[side]=pressed[side+2]=false;pressed[id]=grip;
                if(shop.MenuOpen || !shop.AtShaker || (!Held && (shop.Cycle.Finished || (shop.DemoOrder!=null && !shop.DemoOrder.ReadyToShake)))){
                    if(id>=2 && edge && oldOwner<0){if(side==0)MenuPinch=true;else PinchDown=true;}
                    continue;
                }
                var pos=head.position+origin*(p-hp);
                var rot=origin*q;
                bool near=(pos-vessel.position).sqrMagnitude<=grabRadius*grabRadius;
                Near|=near;
                if(!Held && near && grip && oldOwner<0)BeginGrab(id,p,pos,rot,now);
                if(owner==id && grip){
                    ownerTracked=true;
                    int pairs=shop.Cycle.Count;
                    MoveGrab(id,p,pos,rot,now);
                    if(id<2 && shop.Cycle.Count>pairs){
                        HapticCapabilities caps;
                        if(device.TryGetHapticCapabilities(out caps)&&caps.supportsImpulse)
                            device.SendHapticImpulse(0,shop.Cycle.Finished?.45f:.2f,.045f);
                    }
                }
                Point(side,pos,near);
            }
            if(Held&&!ownerTracked)Drop();
            if(Held)HidePoints();
        }
#else
        public bool PinchDown { get { return false; } }
        public bool MenuPinch { get { return false; } }
#endif
    }
}
