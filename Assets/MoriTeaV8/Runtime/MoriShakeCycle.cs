using UnityEngine;
namespace MoriTeaV8
{
    // Positions are in tracking space. The rig can teleport or turn without
    // contributing a single stroke. Only a complete out-and-back earns credit.
    public sealed class MoriShakeCycle
    {
        public const int Target = 8;
        public const float Travel = .07f;
        const double Window = .78;
        public int Count { get; private set; }
        public bool Running { get; private set; }
        public bool Finished { get { return Count == Target; } }
        public bool Sealed { get; private set; }
        public bool CanSeal { get { return Finished && !Sealed && !Sealing; } }
        public float Progress { get { return (Count + (returning ? .5f : 0f))/Target; } }
        bool returning;
        Vector3 anchor, axis, last;
        double started, previous;
        bool Valid(Vector3 p) { return p.sqrMagnitude < 1000000f; }
        void Rebase(Vector3 p, double now)
        {
            returning=false;
            anchor=last=p;
            started=previous=now;
        }
        internal bool Start(Vector3 p, double now)
        {
            if(Running || Finished || !Valid(p))return false;
            Running=true;
            Rebase(p,now);
            return true;
        }
        // True once per new pair of strokes. Very slow drift, jitter, sample
        // gaps, implausible tracking jumps and one-way reaches do not count.
        internal bool Sample(Vector3 p, double now)
        {
            if(!Running || Finished || !Valid(p) || now<=previous)return false;
            double dt=now-previous;
            float limit=Mathf.Min(.26f,.028f+5.5f*(float)dt);
            if(dt>.18 || (p-last).sqrMagnitude>limit*limit || now-started>Window){
                Rebase(p,now);return false;
            }
            previous=now;last=p;
            Vector3 delta=p-anchor;
            if(!returning){
                if(delta.sqrMagnitude<Travel*Travel || now-started<.035)return false;
                axis=delta.normalized;
                returning=true;anchor=p;started=now;
                return false;
            }
            float length=Vector3.Dot(delta,axis);
            // Track the farthest point before the change in direction.
            if(length>0){anchor=p;return false;}
            if(length > -Travel || now-started<.045)return false;
            Count++;
            Rebase(p,now);
            if(Finished)Running=false;
            return true;
        }
        internal void Release(){Running=false;returning=false;}
        public float Remaining {get;private set;}
        public float Duration {get;private set;}
        public bool Sealing {get { return Remaining>0; }}
        internal bool StartSeal(float duration){
            if(!CanSeal)return false;
            Duration=Remaining=duration>0?duration:3f;
            return true;
        }
        internal bool AdvanceSeal(float dt){
            if(!Sealing || dt<=0)return false;
            Remaining=Mathf.Max(0,Remaining-dt);
            if(Remaining>0)return false;
            Sealed=true;return true;
        }
        public void Reset(){
            Release();Count=0;Sealed=false;Duration=Remaining=0;
        }
    }
}
