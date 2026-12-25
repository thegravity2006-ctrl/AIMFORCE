using System;
using System.Collections.Generic;
namespace Forge {
sealed class Reservation {
    public Shipment source;
    public int row;
    public Reservation(Shipment s,int i){source=s;row=i;}
    public int Key=>source.items[row];
    public void Cancel(){source.planned.Remove(row);}
    public void Use(){
        Cancel();source.sold[row]=source.taken[row]=true;
    }
}
partial class Round {
    public readonly Dictionary<Find,Reservation> reservations=new Dictionary<Find,Reservation>();
    // Only a real deployment consumes warehouse rows. Browsing the lobby or
    // changing a preview angle never removes gear or generates a new raid.
    public void LoadPrepared(bool deploy){
        foreach(var record in user.shipments){
            if(record.planned.Count==0)continue;
            foreach(var entry in new List<KeyValuePair<int,int>>(record.planned)){
                int i=entry.Key,z=entry.Value/100,cell=entry.Value%100,k=record.items[i];
                if(record.sold[i]||cell>=25||!CanPlace(k,z,cell)){record.planned.Remove(i);continue;}
                var piece=NewItem(default,3,k);piece.condition=record.WearAt(i);
                Locate(piece,z,cell);bag.Add(piece);value+=piece.value;
                var ticket=new Reservation(record,i);
                if(deploy)ticket.Use();else reservations.Add(piece,ticket);
            }
        }
        if(deploy){RememberSites();user.Save();}
    }
}
partial class Profile {
    public bool SetGear(Reservation ticket,int slot){
        int k=ticket.Key;
        if(ticket.source.sold[ticket.row]||k<52||k==56||Cargo.Slot(k)!=slot)return false;
        if(Own(slot)){
            var returned=new Shipment{date=DateTime.Now.ToString("yyyy-MM-dd HH:mm"),seed=0};
            int old=Cargo.Product(slot,grades[slot]);
            returned.items.Add(old);returned.sold.Add(false);returned.taken.Add(false);returned.condition.Add(Durability(slot));
            shipments.Add(returned);
        }
        ticket.Use();grades[slot]=Cargo.Tier(k);durability[slot]=ticket.source.WearAt(ticket.row);
        owned|=1<<slot;worn|=1<<slot;Save();return true;
    }
}
}
