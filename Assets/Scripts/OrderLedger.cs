using System;
using System.Collections.Generic;

// Pure simulation: currency stored in cents, no Unity dependency.
namespace FromZero {
    [Serializable] public class Product { public string id,name,sku,color,shape; public float price,cost,gst,weight; public int volume; }
    [Serializable] public class Catalog { public Product[] products; }
    public enum Phase { Choose, Supply, Receive, Stock, Pick, Pack, Invoice, Dispatch, Deliver, Complete }
    [Serializable] public class OrderLedger {
        public int version=1, cash=25000, completed, trust, units, stocked, picked, supplierDue, invoice, cost, reward, cartonCost=60, shippingCost;
        public string sku="", customer="", contract="";
        public bool paid, parcelLoaded, itemInHand, courierInTransit;
        public float elapsed, courierRemaining;
        public Phase phase=Phase.Choose;
        public int[] inventory=new int[32];
        public int productIndex;
        public int Cents(float value) => (int)Math.Round(value*100,MidpointRounding.AwayFromZero);
        public bool Accept(Product p,int index,int quantity,string person,bool express) {
            if(phase!=Phase.Choose && phase!=Phase.Complete || p==null || index<0 || index>=inventory.Length || quantity<1 || quantity>6) return false;
            int buy=Math.Max(0,quantity-inventory[index])*Cents(p.cost);
            if(cash<buy+cartonCost) return false;
            sku=p.id; customer=person; contract=express?"Priority":"Standard"; units=quantity; productIndex=index;
            stocked=0; picked=0; supplierDue=Math.Max(0,units-inventory[index]); cost=0; reward=express?400:0; invoice=quantity*Cents(p.price); shippingCost=0; paid=false; parcelLoaded=false; itemInHand=false;courierInTransit=false;elapsed=0;courierRemaining=0;
            phase=supplierDue>0 ? Phase.Supply : Phase.Pick; return true;
        }
        public bool Purchase(Product p) {
            if(phase!=Phase.Supply || p.id!=sku) return false;
            int amount=supplierDue*Cents(p.cost);
            if(cash<amount+cartonCost) return false;
            cash-=amount; cost+=amount; phase=Phase.Receive; return true;
        }
        public bool Receive() { if(phase!=Phase.Receive)return false; phase=Phase.Stock;return true; }
        public bool StockOne() { if(phase!=Phase.Stock || stocked>=supplierDue)return false; stocked++;inventory[productIndex]++;if(stocked==supplierDue)phase=Phase.Pick;return true; }
        public bool PickOne() { if(phase!=Phase.Pick || inventory[productIndex]<=0||picked>=units||itemInHand)return false; inventory[productIndex]--;picked++;itemInHand=true;if(picked==units)phase=Phase.Pack;return true; }
        public bool PlacePicked(){if(!itemInHand||(phase!=Phase.Pick&&phase!=Phase.Pack))return false;itemInHand=false;return true;}
        public bool Pack() { if(phase!=Phase.Pack||itemInHand||cash<cartonCost)return false;cash-=cartonCost;cost+=cartonCost;phase=Phase.Invoice;return true; }
        public bool Bill() { if(phase!=Phase.Invoice)return false;phase=Phase.Dispatch;return true; }
        public bool Load() { if(phase!=Phase.Dispatch)return false;parcelLoaded=true;phase=Phase.Deliver;return true; }
        public bool Unload() { if(phase!=Phase.Deliver||!parcelLoaded)return false;parcelLoaded=false;return true; }
        public bool Reload() { if(phase!=Phase.Deliver||parcelLoaded||courierInTransit)return false;parcelLoaded=true;return true; }
        public bool Deliver() { if(phase!=Phase.Deliver||parcelLoaded||paid||courierInTransit)return false;if(contract=="Priority"&&elapsed>180)reward=0;cash+=invoice+reward;paid=true;completed++;trust+=contract=="Priority"?2:1;phase=Phase.Complete;return true; }
        public bool Courier(int fee) { if(phase!=Phase.Dispatch||fee<0||cash<fee)return false;shippingCost=fee;cash-=fee;cost+=fee;phase=Phase.Deliver;parcelLoaded=false;courierInTransit=true;courierRemaining=15;return true; }
        public bool Tick(float seconds){if(phase==Phase.Choose||phase==Phase.Complete||seconds<=0)return false;elapsed+=seconds;if(courierInTransit){courierRemaining=Math.Max(0,courierRemaining-seconds);if(courierRemaining<=0){courierInTransit=false;return Deliver();}}return false;}
        public int Profit => invoice+reward-cost;
        public string Money(int cents) => "$"+(cents/100m).ToString("0.00",System.Globalization.CultureInfo.InvariantCulture);
        public bool Valid() => version==1 && cash>=0 && inventory!=null && inventory.Length==32 && productIndex>=0 && productIndex<inventory.Length && units>=0 && units<=6 && stocked>=0 && stocked<=supplierDue && picked>=0 && picked<=units && Enum.IsDefined(typeof(Phase),phase) && Array.TrueForAll(inventory,n=>n>=0) && (!paid||phase==Phase.Complete) && (!courierInTransit||phase==Phase.Deliver&&!parcelLoaded&&!paid) && (!itemInHand||phase==Phase.Pick||phase==Phase.Pack);
    }
}
