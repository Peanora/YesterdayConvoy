using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace YesterdayConvoy
{
    /// <summary>Explicit opt-in rendered UI checks. Never supplies items to a normal game.</summary>
    public sealed class FormationConsumableEvidence : MonoBehaviour
    {
        [Serializable] sealed class Report
        {
            public string scope="Windows Player with normal opening delivery, then fixture settlements through 2-1 and production pickup. The 2-7 roster and items are preset for pointer interaction and combat gating checks.";
            public bool passed,openingSupply,planeSupply,copyOne,copyMerge,removedAll,emptyRetained,reforgedItem,reforgedPiece,combatBlocked,originalPactIcons;
            public int checks;public List<string> exceptions=new List<string>();
        }
        readonly Report report=new Report();FormationBattleController controller;string directory;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Install()
        {
            if(!Environment.GetCommandLineArgs().Contains("-formationConsumableSmoke"))return;
            var go=new GameObject("Consumable UI verification");DontDestroyOnLoad(go);go.AddComponent<FormationConsumableEvidence>();
        }
        void OnEnable()=>Application.logMessageReceived+=Log;
        void OnDisable()=>Application.logMessageReceived-=Log;
        void Log(string message,string trace,LogType type){if(type==LogType.Exception)report.exceptions.Add(message);}
        void Check(bool value,string text){report.checks++;if(!value)throw new InvalidOperationException(text);}
        void Save()=>File.WriteAllText(Path.Combine(directory,"consumable-smoke.json"),JsonUtility.ToJson(report,true));
        IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-formationEvidenceDir");
            directory=Path.GetFullPath(at>=0?args[at+1]:"artifacts/consumables-v09/player");Directory.CreateDirectory(directory);
            var stack=new Stack<IEnumerator>();stack.Push(Work());
            while(stack.Count>0)
            {
                bool next;object value=null;
                try{next=stack.Peek().MoveNext();if(next)value=stack.Peek().Current;}
                catch(Exception error){report.exceptions.Add(error.ToString());Save();Application.Quit(1);yield break;}
                if(!next){stack.Pop();continue;}if(value is IEnumerator nested)stack.Push(nested);else yield return value;
            }
        }
        IEnumerator Shot(string name,float delay=.2f)
        {yield return new WaitForSecondsRealtime(delay);yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(directory,name+".png"));yield return null;}
        Vector2 Target(int instance)
        {
            var rect=controller.FormationRecruitmentTargetRect(instance);
            Check(rect.width>0&&rect.height>0,"Actual board or reserve target exists");return rect.center;
        }
        void Drag(int item,int target)=>DragTo(item,Target(target));
        void DragTo(int item,Vector2 to)
        {
            Check(controller.TryEquipmentTilePoint(item,out var from),"Tool visible in equipment rail");
            Check(controller.ProcessFormationEquipmentPointer(EventType.MouseDown,from),"Real tool pointer down");
            Check(controller.ProcessFormationEquipmentPointer(EventType.MouseDrag,to),"Real tool pointer drag");
            Check(controller.ProcessFormationEquipmentPointer(EventType.MouseUp,to),"Real tool pointer release");
        }

        IEnumerator VerifyToolSupply()
        {
            const string remover=FormationCampaignRun.RemoverKey, furnace=FormationCampaignRun.ReforgerKey;
            var run=controller.Campaign;
            double deadline=Time.realtimeSinceStartupAsDouble+35;
            while(run.OpeningRewardsPending&&Time.realtimeSinceStartupAsDouble<deadline)yield return null;
            report.openingSupply=!run.OpeningRewardsPending&&controller.FormationEquipmentToolCount(remover)==1&&
                controller.FormationEquipmentToolCount(furnace)==0;
            Check(report.openingSupply,"Normal opening delivery supplies one remover and no furnace");
            while(run.CurrentNode.Id!="2-1")
            {
                while(run.HasBlockingChoice)
                {
                    int choice=Array.FindIndex(run.Choices.ToArray(),option=>option.Id is not ("P07" or "EP5" or "ES6"));
                    Check(choice>=0&&controller.ChooseCampaignOption(choice).Success,"Resolve actual choice before "+run.CurrentNode.Id);
                }
                if(!run.NodeSettled)
                    Check(run.SettleBattle(true,1,run.CurrentNode.DefenderCount,0,false)!=null,"Explicit prior battle fixture settlement");
                Check(!run.PendingBalls.Any(drop=>FormationCampaignRun.IsEquipmentTool(drop.Component))&&controller.ContinueCampaign(),"Earlier settlements do not drop tools");
            }
            controller.SetMarketVisible(false);
            yield return new WaitForSecondsRealtime(.85f);
            var drops=run.PendingBalls.Where(drop=>drop.Node=="2-1"&&FormationCampaignRun.IsEquipmentTool(drop.Component)).ToArray();
            Check(drops.Length==2&&drops.Select(drop=>drop.Component).Distinct().Count()==2,"First 2-1 preparation has both dedicated drops");
            yield return Shot("00a-plane-two-tool-drops");
            foreach(var drop in drops)
            {
                Check(controller.TryGroundRewardPoint(drop.Id,out var point),"Dedicated tool is visible on the normal board");
                Check(controller.ProcessFormationRewardPointer(EventType.MouseDown,point)&&
                    controller.ProcessFormationRewardPointer(EventType.MouseUp,point),"Click the visible supply through production pickup");
            }
            yield return Shot("00b-tools-in-flight",.34f);
            yield return new WaitForSecondsRealtime(.8f);
            report.planeSupply=controller.FormationEquipmentToolCount(remover)==2&&controller.FormationEquipmentToolCount(furnace)==1;
            Check(report.planeSupply&&drops.All(drop=>!run.PendingBalls.Contains(drop)),"Both supply pickups increment their fixed-slot counts exactly once");
            yield return Shot("00c-plane-two-tool-counts");
        }

        IEnumerator Work()
        {
            Application.runInBackground=true;FormationBalanceV09.Select(FormationBalanceV09.Variant.B);
            if(SceneManager.GetActiveScene().name!=FormationBattleController.SceneName)yield return SceneManager.LoadSceneAsync(FormationBattleController.SceneName);
            double deadline=Time.realtimeSinceStartupAsDouble+180;
            while(((controller=FindAnyObjectByType<FormationBattleController>())==null||!controller.Ready)&&Time.realtimeSinceStartupAsDouble<deadline)yield return null;
            Check(controller!=null&&controller.Ready,"Actual game scene ready");
            yield return VerifyToolSupply();
            yield return controller.OpenEconomyFixture();
            controller.SetMarketVisible(false);yield return new WaitForSecondsRealtime(1.2f);
            var run=controller.Campaign;var shop=controller.Shop;var target=shop.Bench.Single(p=>FormationCampaignRules.Find(p.Id).Id=="M17");
            const string removalKey=FormationCampaignRun.RemoverKey, reforgeKey=FormationCampaignRun.ReforgerKey;
            var removalSlot=FormationBattleController.FormationEquipmentToolRect(removalKey);
            var reforgeSlot=FormationBattleController.FormationEquipmentToolRect(reforgeKey);
            Check(reforgeSlot.width>0&&reforgeSlot.xMax<removalSlot.xMin&&reforgeSlot.y==removalSlot.y,"Furnace is fixed immediately left of the remover");
            Check(controller.FormationEquipmentToolCount(removalKey)==0&&controller.FormationEquipmentToolCount(reforgeKey)==0,"Both fixed tools start empty before fixture inventory");
            yield return Shot("01-fixed-slots-empty");
            var gear=new[]{run.AddItem("AA"),run.AddItem("EE"),run.AddItem("徽章:海嗣")};gear[1].Stacks=7;
            foreach(var item in gear)Check(run.Equip(item.Instance,target.Instance).Success,"Initial explicit gear fixture");
            var first=run.AddItem(FormationCampaignRun.CopierKey);var second=run.AddItem(FormationCampaignRun.CopierKey);
            var remover=run.AddItem(FormationCampaignRun.RemoverKey);var spare=run.AddItem(FormationCampaignRun.RemoverKey);
            controller.RefreshEconomicEvidencePresentation();
            Check(controller.FormationEquipmentToolCount(removalKey)==2,"Two removers share one count");
            Check(controller.TryEquipmentTilePoint(remover.Instance,out var firstSlot)&&controller.TryEquipmentTilePoint(spare.Instance,out var secondSlot)&&firstSlot==secondSlot&&removalSlot.Contains(firstSlot),"Both removers resolve to the same fixed slot");
            report.originalPactIcons=SynergyBadgePresentation.IconFor("远见")?.name=="foresight"&&SynergyBadgePresentation.IconFor("奇迹")?.name=="miracle";
            Check(report.originalPactIcons,"Original Garrison Pact textures packaged and loaded");
            Check(FormationBattleController.SupplyItemArt(FormationCampaignRun.CopierKey)!=null&&FormationBattleController.SupplyItemArt(FormationCampaignRun.RemoverKey)!=null,"Distinct consumable icons");
            yield return Shot("01-original-pacts-and-consumables");int gold=shop.Gold,stock=shop.Available(target.Id);
            Drag(first.Instance,target.Instance);report.copyOne=shop.Bench.Where(p=>p.Id==target.Id).Sum(p=>ShopTrialModel.Copies(p.Star))==2;
            Check(report.copyOne&&shop.Available(target.Id)==stock-1&&shop.Gold==gold,"Copier creates one finite-stock card without payment");
            yield return Shot("02-copy-arrival");yield return new WaitForSecondsRealtime(1.2f);
            Drag(second.Instance,target.Instance);yield return new WaitForSecondsRealtime(1.3f);
            target=shop.Bench.Single(p=>p.Id==target.Id);report.copyMerge=target.Star==2&&controller.Model.Units.Any(u=>u.Instance==target.Instance&&u.Star==2);
            Check(report.copyMerge,"Real copied third card fuses and updates visible model");
            Check(run.Equipment(target.Instance).Count==3&&run.AllEquipment.Count==5,"Fusion retains three original gear instances; no duplicated gear");
            yield return Shot("03-copy-merge-two-star");
            Drag(remover.Instance,target.Instance);report.removedAll=run.Equipment(target.Instance).Count==0&&gear.All(i=>run.Inventory.Contains(i));
            Check(report.removedAll&&gear[1].Stacks==7&&!run.HasTrait(target,"海嗣"),"All gear returns intact; badge effect removed");
            Check(!run.AllEquipment.Contains(remover)&&run.AllEquipment.Contains(spare),"Exactly one remover consumed");
            Check(controller.FormationEquipmentToolCount(removalKey)==1,"Remover count decrements in place");
            yield return Shot("04-removal-return-flight",.18f);yield return new WaitForSecondsRealtime(.9f);
            Drag(spare.Instance,target.Instance);report.emptyRetained=run.Inventory.Contains(spare);Check(report.emptyRetained,"Empty target retains remover");
            yield return Shot("05-empty-target-retains-tool");
            foreach(var item in gear)Check(controller.UseFormationItem(item.Instance,target.Instance,Target(target.Instance)).Success,"Reequip actual returned item");

            var component=run.AddItem("A");
            var gem=run.AddItem("赤宝石");
            var furnace=run.AddItem(reforgeKey);
            run.AddItem(reforgeKey);
            Check(FormationBattleController.SupplyItemArt(reforgeKey)!=null&&controller.FormationEquipmentToolCount(reforgeKey)==2,"Furnace has a distinct icon and a shared count");
            controller.SetMarketVisible(true);
            yield return new WaitForSecondsRealtime(.5f);
            Check(controller.TryEquipmentTilePoint(furnace.Instance,out var shopTool)&&reforgeSlot.Contains(shopTool),"Furnace stays in place when the store opens");
            Check(controller.TryEquipmentTilePoint(spare.Instance,out var shopRemover)&&removalSlot.Contains(shopRemover),"Remover stays in place when the store opens");
            yield return Shot("06-fixed-slots-shop-open");
            controller.SetMarketVisible(false);
            yield return new WaitForSecondsRealtime(.5f);

            Check(controller.TryEquipmentTilePoint(gem.Instance,out var gemPoint),"Gem is in the normal rail");
            DragTo(furnace.Instance,gemPoint);
            Check(controller.FormationEquipmentToolCount(reforgeKey)==2&&run.Inventory.Contains(gem),"Invalid reforge retains tool and target");
            Check(controller.TryEquipmentTilePoint(component.Instance,out var componentPoint),"Component is in the normal rail");
            var beforeReforge=run.AllEquipment.Select(item=>item.Instance).ToHashSet();
            DragTo(furnace.Instance,componentPoint);
            var replacement=run.Inventory.SingleOrDefault(item=>!beforeReforge.Contains(item.Instance));
            report.reforgedItem=replacement!=null&&replacement.Key.Length==1&&replacement.Key!=component.Key&&!run.AllEquipment.Contains(component);
            Check(report.reforgedItem&&controller.FormationEquipmentToolCount(reforgeKey)==1,"One component becomes a different component and consumes one furnace");
            yield return Shot("07-single-item-reforged");

            var lastFurnace=run.Inventory.Single(item=>item.Key==reforgeKey);
            beforeReforge=run.AllEquipment.Select(item=>item.Instance).ToHashSet();
            Drag(lastFurnace.Instance,target.Instance);
            var returned=run.Inventory.Where(item=>!beforeReforge.Contains(item.Instance)).ToArray();
            report.reforgedPiece=returned.Length==2&&returned.All(item=>item.Key.Length==2)&&run.Equipment(target.Instance).SequenceEqual(new[]{gear[2]});
            Check(report.reforgedPiece&&controller.FormationEquipmentToolCount(reforgeKey)==0,"Role reforge returns its two eligible advanced items, leaves its badge and consumes the last furnace");
            yield return Shot("08-character-reforged-and-zero-count");
            controller.StartBattle();while(controller.FormationBattleOpeningActive)yield return null;
            Check(controller.Model.Phase==FormationPhase.Fighting,"Actual battle starts");
            report.combatBlocked=!controller.ProcessFormationEquipmentPointer(EventType.MouseDown,Vector2.zero)&&!controller.Session.UseItem(spare.Instance,target.Instance).Success;
            Check(report.combatBlocked&&run.Inventory.Contains(spare),"Battle cannot consume tools");
            while(controller.Model.Clock<10&&controller.Model.Phase==FormationPhase.Fighting)
            {for(int i=0;i<10&&controller.Model.Phase==FormationPhase.Fighting;i++){controller.RefreshBalanceTiming();controller.Model.Advance(.025f);}yield return null;}
            yield return Shot("09-actual-battle-use-blocked");Check(report.exceptions.Count==0,"No runtime script exceptions");
            report.passed=true;Save();Debug.Log("CONSUMABLE_SMOKE_PASS: "+report.checks);Application.Quit(0);
        }
    }
}
