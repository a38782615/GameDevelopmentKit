using UnityEngine;
using UnityEngine.InputSystem;

namespace ET.Client
{
    public static class IslandClimateActions
    {
        internal static void ClimateAction(this TidalMapView v, TidalAction action, int index)
        {
            IslandClimate c = v.Player.Climate;
            switch (action)
            {
                case TidalAction.Calendar:
                    v.Controls.Hidden = false;
                    v.Controls.Dialog = TidalAction.Calendar;
                    v.ReleaseStick();
                    break;
                case TidalAction.Season: c.SetSeason(index); break;
                case TidalAction.DayPhase: c.SetPhase((IslandPhase)index); break;
                case TidalAction.Sky: c.SetSky((IslandSky)index); break;
                case TidalAction.ClockRate: c.Speed = index == 0 ? 1 : index == 1 ? 5 : 20; break;
                case TidalAction.NextDay: c.NextDay(); break;
                case TidalAction.WeatherEffects: v.Atmosphere.Effects = !v.Atmosphere.Effects; break;
            }
            v.Controls.Notice = null;
            v.HudDirty = v.MotionDirty = v.ActorDirty = true;
        }

        internal static void CalendarPad(this TidalMapView v, Gamepad pad)
        {
            IslandClimate c = v.Player.Climate;
            if (pad.startButton.wasPressedThisFrame) v.Controls.Dialog = TidalAction.None;
            else if (pad.leftShoulder.wasPressedThisFrame) v.ClimateAction(TidalAction.Season, (c.SeasonIndex + 3) % 4);
            else if (pad.rightShoulder.wasPressedThisFrame) v.ClimateAction(TidalAction.Season, (c.SeasonIndex + 1) % 4);
            else if (pad.buttonSouth.wasPressedThisFrame) v.ClimateAction(TidalAction.ClockRate, c.Speed < 2 ? 1 : c.Speed < 10 ? 2 : 0);
            else if (pad.buttonWest.wasPressedThisFrame) v.ClimateAction(TidalAction.NextDay, 0);
            else if (pad.buttonNorth.wasPressedThisFrame) v.ClimateAction(TidalAction.Sky, ((int)c.Mode + 1) % 4);
            else if (pad.dpad.up.wasPressedThisFrame) v.ClimateAction(TidalAction.DayPhase, 0);
            else if (pad.dpad.right.wasPressedThisFrame) v.ClimateAction(TidalAction.DayPhase, 1);
            else if (pad.dpad.down.wasPressedThisFrame) v.ClimateAction(TidalAction.DayPhase, 2);
            v.HudDirty = v.MotionDirty = v.ActorDirty = true;
        }
    }
}
