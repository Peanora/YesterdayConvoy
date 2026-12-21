using System;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        // The approved M31 ExtraClips are three complete raise/loop/lower sequences.
        // Face() retains the cast direction during the channel, including vertical shots.
        static int FlameAngle(Vector2 facing) =>
            Mathf.Abs(facing.y) < Mathf.Abs(facing.x) * .30f ? 0 : Math.Sign(facing.y);

        // M31 source page measurements, pixels from the actual clip pivot every five
        // native frames (60 Hz). The original page metadata specifies 80 pixels/unit.
        // The loop tips vary by up to two pixels. Keep that portion steady.
        static readonly Vector2[] FlameOrdinary = {
            new(108,66), new(97,84), new(73,112), new(70,119), new(68,123), new(99,106), new(122,78),
            new(126,60), new(125,53), new(122,51), new(117,56), new(111,62), new(108,66)
        };
        static readonly Vector2[] FlameRaise = {
            new(108,66), new(118,92), new(121,147), new(121,154), new(120,158)
        };
        static readonly Vector2[] FlameLevel = {
            new(120,158), new(114,134), new(88,87), new(100,80), new(114,69), new(122,61),
            new(120,62), new(114,63), new(109,66)
        };
        static readonly Vector2[] FlameHigh = {
            new(120,158), new(108,150), new(81,135), new(96,127), new(117,110), new(129,95),
            new(126,89), new(117,78), new(109,68)
        };
        static readonly Vector2[] FlameLow = {
            new(120,158), new(121,114), new(88,31), new(101,46), new(119,71), new(130,93),
            new(127,89), new(118,78), new(110,68)
        };

        static Vector2 SampleFlameTip(Vector2[] path, float sample)
        {
            int i = Mathf.Clamp(Mathf.FloorToInt(sample), 0, path.Length - 2);
            return Vector2.Lerp(path[i], path[i + 1], sample - i);
        }

        Vector3 FlameSourcePoint(FormationActor actor, FormationPresentationAction action, double now)
        {
            if (!bodies.TryGetValue(actor.Id, out var body) || body == null || body.sprite == null)
                return FormationFeedbackContactPoint(actor, actor.Position, .48f);

            float sample = (float)((now - action.At) * action.Rate * 12);
            Vector2 tip;
            if (!action.Skill) tip = SampleFlameTip(FlameOrdinary, sample);
            else if (sample < 4) tip = SampleFlameTip(FlameRaise, sample);
            else
            {
                var tipPath = FlameAngle(actor.Facing) switch { 1 => FlameHigh, -1 => FlameLow, _ => FlameLevel };
                double left = (action.EndAt - now) * action.Rate;
                float lowerAt = (float)(32d / 60 - left);
                tip = SampleFlameTip(tipPath, sample < 6 ? sample - 4 : 2 + Mathf.Max(0, lowerAt) * 12);
            }
            if (body.flipX) tip.x = -tip.x;
            return body.transform.TransformPoint(tip / body.sprite.pixelsPerUnit);
        }

        bool FormationAttackChannel(FormationUnitArt source,FormationActor actor,out string begin,out string cycle,out string end)
        {
            begin=cycle=end=null;int phase=(actor as FormationFighter)?.NativePhase??0;
            if(source.NativeTask!="B13"||phase<=0)return false;
            string stage=phase>1?"2":"1";
            begin="B_Attack_Begin_"+stage;cycle="B_Attack_Loop_"+stage;end="B_Attack_End_"+stage;
            return source.HasAction(begin)&&source.HasAction(cycle)&&source.HasAction(end);
        }
        bool FormationChannel( FormationUnitArt source,FormationActor actor,out string begin,out string cycle,out string end)
        {
            begin=cycle=end=null;int phase=(actor as FormationFighter)?.NativePhase??0;
            if(actor.ArtId=="M31")
            {
                (begin, cycle, end) = FlameAngle(actor.Facing) switch
                {
                    1 => ("extra_skill_up_start", "extra_skill_up_loop", "extra_skill_up_end"),
                    -1 => ("extra_skill_down_start", "extra_skill_down_loop", "extra_skill_down_end"),
                    _ => ("extra_skill_front_start", "extra_skill_front_loop", "extra_skill_front_end")
                };
                return source.HasAction(begin)&&source.HasAction(cycle)&&source.HasAction(end);
            }
            switch(source.NativeTask)
            {
                case "B12":var p=phase>0?"B":"A";begin=p+"_Skill_Begin";cycle=p+"_Skill_Loop";end=p+"_Skill_End";break;
                case "B13":if(phase==0)return false;var stage=phase>1?"2":"1";begin="B_Skill_Begin_"+stage;cycle="B_Skill_Loop_"+stage;end="B_Skill_End_"+stage;break;
                case "B21":var side=actor.Facing.x<0?"B":"A";begin="Skill_Begin_"+side;cycle="Skill_Loop_"+side;end="Skill_End_"+side;break;
                case "B23":var form=phase>0?"B":"A";begin=form+"_Skill_2_Begin";cycle=form+"_Skill_2_Loop";end=form+"_Skill_2_End";break;
                case "B25":begin="A_Skill_1_Begin";cycle="A_Skill_1_Loop";end="A_Skill_1_End";break;
                case "B26":begin="Skill_2_Begin";cycle="Skill_2_Loop";end="Skill_2_End";break;
                case "WIS_APRIL_G9":
                    if(Campaign?.WisadelSkill!=3)return false;
                    begin="Skill_3_Begin";cycle="Skill_3_Loop";end="Skill_3_End";break;
                default:return false;
            }
            return source.HasAction(begin)&&source.HasAction(cycle)&&source.HasAction(end);
        }
        float FormationSourceDuration(FormationUnitArt source,FormationActor actor,bool skill,string key)
        {
            if(skill&&source.NativeTask=="STEAM")return Model.SteamSourceDuration;
            if(!skill&&FormationAttackChannel(source,actor,out var attackBegin,out var attackCycle,out var attackEnd))
                return source.Duration(attackBegin)+source.Duration(attackCycle)+source.Duration(attackEnd);
            if(skill&&FormationChannel(source,actor,out var begin,out var cycle,out var end))
            {
                if(source.NativeTask=="WIS_APRIL_G9")
                    return source.Duration(begin)+((actor as FormationFighter)?.Star>=3?11:5)*FormationBattleModel.WisadelShellInterval*FormationVisualRate+
                        source.ContactTime(cycle)+FormationBattleModel.WisadelShellMinimumFlight*FormationVisualRate+source.Duration(end);
                return Mathf.Max(source.Duration(begin)+source.Duration(cycle)+source.Duration(end),(FormationCampaignRules.Find(actor.ArtId)?.ActionSeconds??0)*FormationVisualRate);
            }
            return source.Duration(key);
        }
        float FormationSourceContact(FormationUnitArt source,FormationActor actor,bool skill,string key)
        {
            if(skill&&source.NativeTask=="STEAM")return FormationBattleModel.SteamSourceContact;
            if(actor.ArtId=="B21"&&skill)return source.ContactTime(SuiClawMotion);
            string begin,cycle,end;
            bool channel=skill?FormationChannel(source,actor,out begin,out cycle,out end):FormationAttackChannel(source,actor,out begin,out cycle,out end);
            if(!channel)return source.ContactTime(key);
            float offset=0;
            foreach(var part in new[]{begin,cycle,end})
            {
                float contact=source.ContactTime(part);
                if(!float.IsNaN(contact))return offset+contact;
                offset+=source.Duration(part);
            }
            return float.NaN;
        }
        bool PresentFormationChannel(FormationUnitArt source,FormationActor actor,double now,ref string key,ref double age,ref bool loop,bool skill=true)
        {
            string begin,cycle,end;
            bool channel=skill?FormationChannel(source,actor,out begin,out cycle,out end):FormationAttackChannel(source,actor,out begin,out cycle,out end);
            if(!channel)return false;
            double rate=actor.PresentationRate>0?actor.PresentationRate:FormationVisualRate;
            double elapsed=Math.Max(0,now-actor.PresentationStartedAt)*rate;
            double window=Math.Max(actor.PresentationDuration*rate,FormationSourceDuration(source,actor,skill,begin));
            if(source.NativeTask=="B21"&&actor.Id<0)window=Math.Max(window,(Model.PresentationBusyUntil(actor)-actor.PresentationStartedAt)*rate+source.Duration(end));
            double beginDuration=source.Duration(begin),endDuration=source.Duration(end);
            if(elapsed<beginDuration){key=begin;age=elapsed;loop=false;}
            else if(elapsed>=window-endDuration){key=end;age=Math.Max(0,elapsed-(window-endDuration));loop=false;}
            else
            {
                key=cycle;age=elapsed-beginDuration;loop=true;
                // Restart from the same source windup for each actual shell.
                if(source.NativeTask=="WIS_APRIL_G9")
                {
                    int intervals=(actor as FormationFighter)?.Star>=3?11:5;
                    double cadence=FormationBattleModel.WisadelShellInterval*rate;
                    age-=Math.Min(intervals,Math.Floor(age/cadence))*cadence;loop=false;
                }
            }
            return true;
        }
    }
    public sealed partial class FormationBattleModel
    {
        internal double PresentationBusyUntil(FormationActor actor)=>State(actor).BusyUntil;
    }
}
