using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    /// <summary>Original procedural icons; no external artwork or runtime file dependencies.</summary>
    static class FormationConsumableArt
    {
        static readonly Dictionary<string,Texture2D> icons=new Dictionary<string,Texture2D>();
        static readonly Color RemoverAccent = new Color(1, .74f, .30f);
        static Texture2D removerGlyph;

        internal static Texture2D RemoverGlyph()
        {
            if (removerGlyph != null) return removerGlyph;
            // Crop the shared wrench geometry closely for display on paper cards.
            const int left = 21, bottom = 20, width = 83, height = 85;
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = DrawRemoverPixel(new Vector2(x + left, y + bottom), Color.clear, Color.clear);

            removerGlyph = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "Convoy equipment remover symbol",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            removerGlyph.SetPixels(pixels);
            removerGlyph.Apply(false, true);
            return removerGlyph;
        }

        static Color DrawRemoverPixel(Vector2 point, Color background, Color hole)
        {
            var handleEnd = new Vector2(30, 29);
            var handleJoint = new Vector2(68, 67);
            var handle = handleJoint - handleEnd;
            float progress = Mathf.Clamp01(Vector2.Dot(point - handleEnd, handle) / handle.sqrMagnitude);
            float distanceToHandle = Vector2.Distance(point, handleEnd + progress * handle);
            if (distanceToHandle < 10) background = new Color(.76f, .82f, .80f);
            if (distanceToHandle < 5) background = RemoverAccent;
            float jaw = Vector2.Distance(point, new Vector2(77, 78));
            if (jaw < 27 && jaw > 14 && point.x + point.y < 177) background = RemoverAccent;
            if (jaw < 23 && jaw > 18 && point.x + point.y < 171) background = new Color(.98f, .88f, .61f);
            return Vector2.Distance(point, handleEnd) < 5 ? hole : background;
        }

        public static Texture2D Icon(string key)
        {
            if(icons.TryGetValue(key,out var cached)&&cached!=null)return cached;
            const int size=128;
            bool copy=key==FormationCampaignRun.CopierKey, reforge=key==FormationCampaignRun.ReforgerKey;
            var accent=copy?new Color(.36f,.85f,1):reforge?new Color(1,.53f,.33f):RemoverAccent;
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                Vector2 p=new Vector2(x,y);Color c=new Color(.075f,.11f,.14f);
                bool Box(float l,float b,float w,float h)=>x>=l&&x<l+w&&y>=b&&y<b+h;
                if(Box(3,3,122,122))c=Color.Lerp(c,new Color(.20f,.27f,.30f),y/190f);
                if((Box(4,4,120,2)||Box(4,122,120,2)||Box(4,4,2,120)||Box(122,4,2,120)))c=accent*.65f;
                if(copy)
                {
                    if(Box(27,40,55,66))c=accent*.70f;
                    if(Box(31,44,47,58))c=new Color(.10f,.22f,.28f);
                    if(Box(45,22,56,68))c=new Color(.82f,.92f,.94f);
                    if(Box(50,27,46,58))c=new Color(.10f,.23f,.30f);
                    if(Box(57,72,32,4)||Box(57,62,24,3))c=accent;
                    if(Box(70,35,5,20)||Box(62,43,21,5))c=accent;
                }
                else if(reforge)
                {
                    float radius=Vector2.Distance(p,new Vector2(64,62));
                    if(radius>=25&&radius<=34&&(x<=64||y<=62||x+y<=140))c=accent;
                    if(x>=70&&x<=97&&y>=77&&y<=104&&x+y>=174)c=accent;
                    if(Box(55,52,18,20))c=new Color(1,.81f,.55f);
                }
                else c=DrawRemoverPixel(p,c,new Color(.09f,.16f,.19f));
                if((Box(12,12,4,4)||Box(112,112,4,4)))c=accent;
                c.a=1;pixels[y*size+x]=c;
            }
            string name=copy?"Convoy copier":reforge?"Convoy equipment reforge":"Convoy equipment remover";
            var icon=new Texture2D(size,size,TextureFormat.RGBA32,false){name=name,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
            icon.SetPixels(pixels);icon.Apply(false,true);icons[key]=icon;return icon;
        }
    }
    public sealed partial class FormationBattleController
    {
        double consumableUsedAt=-100;
        Rect consumableTarget;
        string consumableUsedKey;
        readonly List<(string Key,int Slot)> consumableFlights=new List<(string,int)>();

        internal ShopTrialModel.Result UseFormationItem(int itemInstance,int pieceInstance,Vector2 origin)
        {
            var item=Campaign?.Inventory.FirstOrDefault(i=>i.Instance==itemInstance);
            string key=item?.Key;
            EnsureOriginalShop();
            var snapshot=approvedShop.CaptureShopFlowSnapshot();
            var removed = key == FormationCampaignRun.RemoverKey
                ? Campaign.Equipment(pieceInstance).Select(gear => gear.Instance).ToHashSet() : null;
            var oldInventory = key == FormationCampaignRun.ReforgerKey
                ? EquipmentRailInventory.Select(gear => gear.Instance).ToHashSet() : null;
            var result=ShopAction(()=>Session.UseItem(itemInstance,pieceInstance),key==FormationCampaignRun.CopierKey,origin);
            if(result.Success&&FormationCampaignRun.IsConsumable(key))
            {
                BeginConsumableFeedback(key, snapshot.Bounds.TryGetValue(pieceInstance, out var bounds)
                    ? bounds : new Rect(origin - Vector2.one * 24, Vector2.one * 48));
                if (removed != null || oldInventory != null)
                {
                    var inventory = EquipmentRailInventory;
                    for (int slot = 0; slot < inventory.Count; slot++)
                    {
                        var gear = inventory[slot];
                        if (removed?.Contains(gear.Instance) == true || oldInventory?.Contains(gear.Instance) == false)
                            consumableFlights.Add((gear.Key, slot));
                    }
                    if (oldInventory != null && consumableFlights.Count > 0)
                        RevealEquipmentSlot(consumableFlights[^1].Slot);
                }
            }
            return result;
        }

        internal ShopTrialModel.Result UseFormationReforger(int toolInstance, int targetInstance, Vector2 origin)
        {
            var result = Session.UseReforger(toolInstance, targetInstance);
            CampaignAction(result);
            if (!result.Success) return result;

            BeginConsumableFeedback(FormationCampaignRun.ReforgerKey, new Rect(origin - Vector2.one * 20, Vector2.one * 40));
            var inventory = EquipmentRailInventory;
            for (int slot = 0; slot < inventory.Count; slot++)
            {
                var gear = inventory[slot];
                if (gear.Instance != result.Instance) continue;
                RevealEquipmentSlot(slot);
                consumableFlights.Add((gear.Key, slot));
                break;
            }
            return result;
        }

        void BeginConsumableFeedback(string key, Rect target)
        {
            consumableUsedAt = Time.unscaledTimeAsDouble;
            consumableUsedKey = key;
            consumableTarget = target;
            consumableFlights.Clear();
        }

        void DrawConsumableFeedback()
        {
            float age=(float)(Time.unscaledTimeAsDouble-consumableUsedAt);
            if(age<0||age>.8f)return;
            float t=age/.8f;Color before=GUI.color;
            GUI.color=new Color(1,1,1,1-t);
            Rect frame=consumableTarget;frame.xMin-=6+10*t;frame.xMax+=6+10*t;
            frame.yMin-=6+10*t;frame.yMax+=6+10*t;
            Color accent = consumableUsedKey switch
            {
                FormationCampaignRun.CopierKey => new Color(.35f, .86f, 1),
                FormationCampaignRun.ReforgerKey => new Color(1, .56f, .36f),
                _ => OperationsGold
            };
            ApprovedUi.Border(frame, accent, 2);
            foreach (var flight in consumableFlights)
            {
                Vector2 point = Vector2.Lerp(consumableTarget.center, EquipmentFlightTarget(flight.Slot), Mathf.SmoothStep(0, 1, t));
                point.y -= Mathf.Sin(t * Mathf.PI) * 48;
                DrawSupplyItem(new Rect(point - Vector2.one * 19, Vector2.one * 38), flight.Key);
            }
            GUI.color=before;
        }
    }
}
