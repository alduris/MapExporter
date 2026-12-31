using System;
using HUD;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using MoreSlugcats;
using UnityEngine;

namespace MapExporterNew.Hooks
{
    /// <summary>
    /// Fixes a lot of crashes
    /// </summary>
    internal static class CrashFixHooks
    {
        public static void Apply()
        {
            On.ScavengersWorldAI.WorldFloodFiller.Update += IgnoreScavAIComplaints;
            On.SeedCob.FreezingPaletteUpdate += SeedCob_FreezingPaletteUpdate;
            On.MoreSlugcats.BlinkingFlower.DrawSprites += BlinkingFlower_DrawSprites;
            On.RoomCamera.ApplyEffectColorsToPaletteTexture += EffectColorOOBFix;
            On.Watcher.WatcherRoomSpecificScript.WRSA_J01.UpdateObjects += WRSA_J01_UpdateObjects;
            IL.GhostCreatureSedater.Update += GhostCreatureSedater_Update;
            On.ShelterDoor.ctor += ShelterDoor_ctor;
            IL.CreatureSpecificAImap.LoadFromCompressedFloatGrid += CreatureSpecificAImap_LoadFromCompressedFloatGrid;
            _ = new Hook(typeof(CLOracleBehavior).GetProperty(nameof(CLOracleBehavior.dialogBox)).GetGetMethod(), CLOracleBehavior_get_dialogBox);
        }

        private static void CreatureSpecificAImap_LoadFromCompressedFloatGrid(ILContext il)
        {
            // Goal: prevent weird index out of bounds crash when the room AI float array is malformed
            var c = new ILCursor(il);
            ILLabel brTo = c.DefineLabel();

            // Match spot
            c.GotoNext(MoveType.AfterLabel, x => x.MatchLdarg(0), x => x.MatchLdfld<CreatureSpecificAImap>(nameof(CreatureSpecificAImap.floatGrid)));

            // Define break condition
            c.Emit(OpCodes.Ldloc_0);
            c.Emit(OpCodes.Ldarg_1);
            c.EmitDelegate((int ptr, float[] floatArray) => ptr < floatArray.Length);

            // Add break logic
            c.Emit(OpCodes.Brtrue, brTo);
            c.Emit(OpCodes.Ret);
            c.MarkLabel(brTo);

        }

        private static DialogBox CLOracleBehavior_get_dialogBox(Func<CLOracleBehavior, DialogBox> orig, CLOracleBehavior self)
        {
            // No dialog box for you!
            return null;
        }

        private static void ShelterDoor_ctor(On.ShelterDoor.orig_ctor orig, ShelterDoor self, Room room)
        {
            try
            {
                orig(self, room);
            }
            catch
            {
                // I have no clue why but I had a shelter randomly throw on a line that it should not have thrown on
                Plugin.Logger.LogWarning("SHELTER DOOR THREW IN " + room.abstractRoom.name);
            }
        }

        private static void GhostCreatureSedater_Update(ILContext il)
        {
            // Hopefully this exception gets fixed in the future and I can remove this. Basically it's just missing a ModManager.MMF check
            var c = new ILCursor(il);
            c.GotoNext(MoveType.AfterLabel, x => x.MatchLdsfld<MMF>(nameof(MMF.cfgVanillaExploits)));

            Instruction temp = c.Next;
            ILLabel brTo = null;
            c.GotoNext(x => x.MatchBrtrue(out brTo));

            c.Goto(temp);
            c.EmitDelegate(() => ModManager.MMF);
            c.Emit(OpCodes.Brfalse, brTo);
        }

        private static void IgnoreScavAIComplaints(On.ScavengersWorldAI.WorldFloodFiller.orig_Update orig, ScavengersWorldAI.WorldFloodFiller self)
        {
            // ignores broken world connections that cause crashes sometimes
            self.finished = true;
        }

        private static void SeedCob_FreezingPaletteUpdate(On.SeedCob.orig_FreezingPaletteUpdate orig, SeedCob self, RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
        {
            if (self.room != null)
            {
                orig(self, sLeaser, rCam);
            }
        }

        private static void BlinkingFlower_DrawSprites(On.MoreSlugcats.BlinkingFlower.orig_DrawSprites orig, BlinkingFlower self, RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
        {
            if (self.room == null)
            {
                foreach (var sprite in sLeaser.sprites)
                {
                    sprite.isVisible = false;
                }
            }
            else
            {
                orig(self, sLeaser, rCam, timeStacker, camPos);
            }
        }

        private static void EffectColorOOBFix(On.RoomCamera.orig_ApplyEffectColorsToPaletteTexture orig, RoomCamera self, ref Texture2D texture, int color1, int color2)
        {
            color1 = Math.Min(color1, 21);
            color2 = Math.Min(color2, 21);
            orig(self, ref texture, color1, color2);
        }

        private static void WRSA_J01_UpdateObjects(On.Watcher.WatcherRoomSpecificScript.WRSA_J01.orig_UpdateObjects orig, Watcher.WatcherRoomSpecificScript.WRSA_J01 self)
        {
            // No follow camera object check, just turn on the eyes for hint purposes
            self.leftEye.active = true;
            self.rightEye.active = true;
            self.centerEye1.active = true;
        }
    }
}
