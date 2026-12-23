using UnityEngine;
using UnityEngine.Events;
namespace MoriTeaV8
{
    public sealed class MoriShop : MonoBehaviour
    {
        [Tooltip("Assign the player body collider to reject hand contacts.")]
        public Collider playerBody;
        public MoriZone[] zones;
        public GameObject finishedCup;
        public Transform shakerVessel;
        public GameObject lockedSign, readySign;
        [Min(.25f)] public float sealSeconds=3f;
        public UnityEvent onSealStarted = new UnityEvent();
        public UnityEvent onSealComplete = new UnityEvent();
        public UnityEvent onOrderAccepted = new UnityEvent();
        public UnityEvent onCustomerReview = new UnityEvent();
        MoriZone sealingZone;
        public UnityEvent onShakeComplete = new UnityEvent();
        public UnityEvent onShakePair = new UnityEvent();
        public UnityEvent onSealBlocked = new UnityEvent();
        [Tooltip("For custom orders, a GameManager can call SetShakeAllowed after checking ingredients.")]
        [SerializeField] bool allowShake = true;
        readonly MoriShakeCycle teamCycle = new MoriShakeCycle();
        public bool MenuOpen { get; set; }
        public MoriOrder DemoOrder {get; set;}
        public MoriShakeCycle Cycle {get { return DemoOrder==null ? teamCycle : DemoOrder.Cycle; }}
        public MoriZone Current {get; private set;}
        public string Feedback { get; private set; }
        public bool CanSeal { get { return Cycle.CanSeal; } }
        public bool LastAccepted {get; private set;}

        public void SetShakeAllowed(bool ready) { allowShake=ready; }
        public void ResetDrink()
        {
            ReturnShaker();sealingZone=null;
            if (DemoOrder!=null) DemoOrder.Reset();
            else teamCycle.Reset();
            LastAccepted=false;Feedback="";
            Visuals();
        }
        void Visuals()
        {
            bool locked=!CanSeal&&!Cycle.Sealing&&!Cycle.Sealed;
            if(lockedSign && lockedSign.activeSelf!=locked)lockedSign.SetActive(locked);
            if(readySign && readySign.activeSelf!=CanSeal)readySign.SetActive(CanSeal);
        }
        void Start(){ Visuals(); }
        void Update(){if(!MenuOpen)Tick(Time.deltaTime);}
        internal void Tick(float seconds){
            if(DemoOrder!=null){
                var oldState=DemoOrder.State;
                bool previousMiss=DemoOrder.SpeedMiss;
                DemoOrder.Tick(seconds);
                if(oldState!=DemoOrder.State || (!previousMiss&&DemoOrder.SpeedMiss)){
                    if(DemoOrder.State==MoriOrder.Phase.Complete||DemoOrder.SpeedMiss){ReturnShaker();sealingZone=null;}
                    Visuals();
                }
            }
            if(!Cycle.AdvanceSeal(seconds))return;
            var z=sealingZone;sealingZone=null;
            Visuals();
            Feedback="Sealed. Serve at 10.";
            if(z)z.onUse.Invoke();
            onSealComplete.Invoke();
        }
        public bool AtShaker { get { return isActiveAndEnabled && Current && Current.IsCurrent &&
            Current.id==TeaStation.Shaker && Current.DistanceSquared()<float.PositiveInfinity; } }
        internal bool StartGrab(Vector3 trackingPosition,double now)
        {
            LastAccepted=false;
            if(MenuOpen || !AtShaker || !allowShake || (DemoOrder!=null && !DemoOrder.ReadyToShake))return false;
            return Cycle.Start(trackingPosition,now);
        }
        internal void MoveGrab(Vector3 trackingPosition,double now)
        {
            if(!AtShaker || !Cycle.Sample(trackingPosition,now))return;
            var source=Current;
            bool completed=Cycle.Finished;
            Visuals();
            onShakePair.Invoke();
            if(!completed || !Cycle.Finished)return;
            Feedback="Shake complete. Go to 09 SEAL.";
            LastAccepted=true;
            source.onUse.Invoke();
            onShakeComplete.Invoke();
        }
        void ReturnShaker()
        {
            var grab=GetComponent<MoriGrab>();
            if(grab)grab.Drop();
            Cycle.Release();
        }
        public void Refresh()
        {
            if (!isActiveAndEnabled || zones == null) return;
            MoriZone next = null;
            float best = float.PositiveInfinity;
            foreach (var zone in zones)
            {
                if (!zone) continue;
                float distance = zone.DistanceSquared();
                if (distance < best) { best = distance; next = zone; }
            }
            if (next == Current) return;
            var previous = Current;
            if(previous && previous.id==TeaStation.Shaker)ReturnShaker();
            Current = next;
            if (previous) previous.Select(false);
            if (Current) Current.Select(true);
        }
        internal void TryUse(MoriZone z)
        {
            LastAccepted=false;
            if(MenuOpen || !isActiveAndEnabled || !z || z!=Current || !z.IsCurrent || !(z.DistanceSquared()<float.PositiveInfinity))return;
            TeaStation id=z.id;
            if(DemoOrder!=null){
                var previous=DemoOrder.State;
                Feedback=DemoOrder.Press(id,sealSeconds);
                LastAccepted=DemoOrder.LastAccepted;
                if(LastAccepted && id==TeaStation.Delivery && previous!=MoriOrder.Phase.Preparing){
                    if(previous==MoriOrder.Phase.Greeting)onOrderAccepted.Invoke();
                    if(previous==MoriOrder.Phase.Taste)onCustomerReview.Invoke();
                    Visuals();return;
                }
            }else{
                var gate=teamCycle;
                if(gate.Sealing) Feedback="Seal in progress.";
                else if(gate.Running) Feedback="Move the shaker back and forth.";
                else if(id==TeaStation.Shaker){
                    Feedback=gate.Finished?"Already shaken.":(allowShake?"Grab the shaker.":"Finish ingredients first.");
                }else if(id==TeaStation.Sealer){
                    LastAccepted=gate.StartSeal(sealSeconds);
                    Feedback=LastAccepted?"Sealing...":(gate.Sealed?"Already sealed.":"Use 08 SHAKE first.");
                }else if(id==TeaStation.Delivery){
                    LastAccepted=gate.Sealed;
                    Feedback=LastAccepted?"Drink served":"Seal before delivery.";
                }else{
                    LastAccepted=!gate.Finished;
                    Feedback=LastAccepted?"Ingredient station":"Finish this drink before changing ingredients.";
                }
            }
            Visuals();
            if(!LastAccepted){
                if(id==TeaStation.Sealer)onSealBlocked.Invoke();
                return;
            }
            if(id==TeaStation.Sealer){sealingZone=z;onSealStarted.Invoke();return;}
            z.onUse.Invoke();
            if(DemoOrder==null && id==TeaStation.Delivery){teamCycle.Reset();Visuals();}
        }
        void LateUpdate(){Refresh();}
        void OnDisable(){ReturnShaker();if(Current)Current.Select(false);Current=null;}
        // Bind your action's pressed callback here. The zone-level Use method
        // passes through the very same gate for event-based integrations.
        public void Interact(){ LastAccepted=false;Refresh();if(Current)Current.Use(); }
    }
}
