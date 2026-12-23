using System;
using UnityEngine;
namespace MoriTeaV8 {
    [Serializable]
    public sealed class MoriCareer {
        const string Slot="MoriTea.Career.v8";
        public int level=1,cash,cleared,branches=1,tables,sold,revenue,bonus,mask,streak,missed,best,bubbles,juices,blacks;
        public float remaining=90,patience=40;
        public bool jar,seal,started,won,expired;
        public static readonly string[] Names={"Mori Tea","Garden Cafe","Lantern Lane"};
        public static readonly string[] Titles={"First pour","Fruit break","Tea flight","Speed streak","Double tickets"};
        public static readonly string[] Goals={"Serve at least 2 drinks","Serve juice and bubble tea","Serve all three drinks","Two in a row under 40s each","Two orders of two drinks"};
        public static readonly int[] Rent={0,85,165}, Seconds={90,100,120,120,150};
        public static int ShopFor(int n){return (n-1)/2;}
        public static string Clock(float t){int n=Math.Max(0,(int)Math.Ceiling(t));return (n/60).ToString("00")+":"+(n%60).ToString("00");}
        public int District=>ShopFor(level);

        public int Guest=>GuestAt(sold);
        public int DrinkCount=>Math.Min(3,Math.Max(level,cleared+1));
        // Keep recipes stable across retries and reloads. Start each block with
        // the featured drink, then vary the order of the other two.
        public int GuestAt(int n){
            int k=n+missed;
            if(DrinkCount==1)return 0;
            if(DrinkCount==2)return (k+(level==2?1:0))%2;
            int first=level==3?2:level==1?0:1;
            int direction=level!=5&&(k/3)%2==1?2:1;
            return (first+direction*(k%3))%3;
        }
        public int Person(int n){return level==5?n/2:n+missed;}
        public int Look(int n){return LookForPerson(Person(n));}
        public int LookForPerson(int n){return (2*(level-1)+n)%9;}
        public int Line(int ticket){return expired?0:Math.Min(3,(level==4?3:level>=3?2:1)+tables);}
        public string Breakdown{
            get{
                string s="";
                if(bubbles>0)s=bubbles+" bubble tea";
                if(juices>0)s+=(s==""?"":"   /   ")+juices+" mango juice";
                if(blacks>0)s+=(s==""?"":"   /   ")+blacks+" black tea";
                return s==""?"No drinks served":s;
            }
        }
        public int Price(int drink)=>45+5*drink+10*District+(jar?10:0)+5*tables;
        public bool Complete=>expired;
        public int TableCost=>tables==0?45:85;
        public bool Available(int n)=>n>=1&&n<=5&&n<=cleared+1&&ShopFor(n)<branches;
        public int Types=>(mask&1)+((mask>>1)&1)+((mask>>2)&1);
        public bool Met=>level==1?sold>=2:level==2?(mask&3)==3:level==3?mask==7:level==4?best>=2:sold>=4;
        public string Progress=>Met?sold+" sold":level==4?streak+"/2 fast":level==5?(sold/2)+"/2 pairs":
            level==3?Types+"/3 kinds":level==2?((mask&1)+((mask>>1)&1))+"/2 kinds":sold+"/2";
        public static MoriCareer Load(){
            try{
                var c=JsonUtility.FromJson<MoriCareer>(PlayerPrefs.GetString(Slot,"{}"));
                if(c!=null&&c.level>0&&c.level<=5&&c.branches>=1&&c.branches<=3&&c.Available(c.level)&&c.cash>=0&&c.sold>=0&&c.tables>=0&&c.tables<=2&&c.remaining>=0&&c.remaining<=Seconds[c.level-1])return c;
            }catch(Exception e){Debug.LogWarning(e.Message);}
            return new MoriCareer();
        }
        public void Save(){PlayerPrefs.SetString(Slot,JsonUtility.ToJson(this));PlayerPrefs.Save();}
        public bool StartLevel(int l){
            if(!Available(l))return false;
            level=l;started=won=expired=false;remaining=Seconds[l-1];patience=40;
            sold=revenue=bonus=mask=streak=missed=best=bubbles=juices=blacks=0;Save();return true;
        }
        public void StartClock(){if(!started){started=true;Save();}}
        // Result codes 1 and 2 indicate end of shift and a lost speed ticket.
        public int Advance(float dt,bool activeTicket){
            if(!started||expired||dt<=0)return 0;
            remaining=Math.Max(0,remaining-dt);
            if(remaining<=0){
                expired=true;won=Met;
                if(won&&level>cleared){cleared=level;bonus=20;cash+=bonus;}
                Save();return 1;
            }
            if(level==4&&activeTicket){
                patience=Math.Max(0,patience-dt);
                if(patience<=0){patience=40;missed++;streak=0;Save();return 2;}
            }
            return 0;
        }
        internal int Pay(int drink,int ticket){
            if(!started||expired||remaining<=0||ticket!=sold||Guest!=drink)return 0;
            int price=Price(drink);cash+=price;revenue+=price;sold++;mask|=1<<drink;
            if(drink==0)bubbles++;else if(drink==1)juices++;else blacks++;
            if(level==4){streak++;best=Math.Max(best,streak);patience=40;}
            Save();return price;
        }
        public bool Buy(int product){
            int cost;
            switch(product){
                case 0:if(tables>=2)return false;cost=TableCost;break;
                case 1:if(jar)return false;cost=90;break;
                case 2:if(seal)return false;cost=120;break;
                case 3:if(branches>=3||cleared<2*branches)return false;cost=Rent[branches];break;
                default:return false;
            }
            if(cash<cost)return false;
            cash-=cost;
            if(product==0)tables++;else if(product==1)jar=true;else if(product==2)seal=true;else branches++;
            Save();return true;
        }
    }
}
