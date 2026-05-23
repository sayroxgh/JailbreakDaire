using System;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Utils;
using CounterStrikeSharp.API.Modules.Memory; 

using Vector = CounterStrikeSharp.API.Modules.Utils.Vector;

namespace DairePlugin;

public class DairePlugin : BasePlugin
{
    public override string ModuleName => " Jailbreak: Daire Plugin";
    public override string ModuleVersion => "1.0.0";
    public override string ModuleAuthor => "Sayrox";

    private List<uint> _frozenPlayers = new();
    private static readonly string Prefix = $" {ChatColors.Default}[{ChatColors.Gold}Sayrox {ChatColors.Default}] {ChatColors.Blue}» {ChatColors.Default}";

    private void PlayGlobalSound(string soundPath)
    {
        foreach (var player in Utilities.GetPlayers().Where(p => p.IsValid && !p.IsBot))
        {
            player.ExecuteClientCommand($"play {soundPath}");
        }
    }

    private void ChangeMovetype(CBasePlayerPawn pawn, MoveType_t movetype, Color? glow)
    {
        pawn.MoveType = movetype;
        Schema.SetSchemaValue(pawn.Handle, "CBaseEntity", "m_nActualMoveType", (int)movetype);
        Utilities.SetStateChanged(pawn, "CBaseEntity", "m_MoveType");
        
        if (glow.HasValue)
        {
            Glow(pawn, glow.Value);
        }
    }

    private void Glow(CBasePlayerPawn pawn, Color color)
    {
        pawn.RenderMode = (RenderMode_t)1;
        pawn.Render = color;
        Utilities.SetStateChanged(pawn, "CBaseModelEntity", "m_clrRender");
    }

    private void FreezePlayer(CCSPlayerController player)
    {
        var pawn = player.PlayerPawn.Value;
        if (pawn == null) return;

        pawn.Teleport(null, null, Vector.Zero);
        ChangeMovetype(pawn, MoveType_t.MOVETYPE_NONE, Color.SkyBlue);
        _frozenPlayers.Add(player.Index);
    }

    private void UnfreezePlayer(CCSPlayerController player)
    {
        var pawn = player.PlayerPawn.Value;
        if (pawn == null) return;

        pawn.Teleport(null, null, Vector.Zero);
        ChangeMovetype(pawn, MoveType_t.MOVETYPE_WALK, Color.White);
    }

    [ConsoleCommand("css_daire", "T oyuncularini etrafinizda daire seklinde dizer ve dondurur")]
    public void Command_Daire(CCSPlayerController? player, CommandInfo info)
    {
        if (player == null || !player.IsValid || !player.PawnIsAlive) return;

        bool hasGeneric = AdminManager.PlayerHasPermissions(player, "@css/generic");
        if (!hasGeneric)
        {
            player.PrintToChat($"{Prefix}{ChatColors.Red}Bu komutu kullanma yetkiniz yok!");
            return;
        }

        if (info.ArgCount < 2 || !float.TryParse(info.GetArg(1), out float radius) || radius <= 0)
        {
            player.PrintToChat($"{Prefix}{ChatColors.Red}Hatali Kullanim! Dogru kullanim: !daire <sayi>");
            return;
        }

        var centerPos = player.PlayerPawn.Value?.AbsOrigin;
        if (centerPos == null) return;

        var tPlayers = Utilities.GetPlayers().Where(p => p.IsValid && !p.IsBot && p.PawnIsAlive && p.TeamNum == 2).ToList();
        if (tPlayers.Count == 0)
        {
            player.PrintToChat($"{Prefix}{ChatColors.Red}Etrafta dizilecek yasayan T oyuncusu bulunamadi!");
            return;
        }

        _frozenPlayers.Clear();
        int playerCount = tPlayers.Count;
        float angleStep = (float)(2 * Math.PI) / playerCount;

        for (int i = 0; i < playerCount; i++)
        {
            var tPlayer = tPlayers[i];
            var pawn = tPlayer.PlayerPawn.Value;
            if (pawn == null) continue;

            float currentAngle = i * angleStep;
            float targetX = centerPos.X + (radius * (float)Math.Cos(currentAngle));
            float targetY = centerPos.Y + (radius * (float)Math.Sin(currentAngle));
            float targetZ = centerPos.Z + 10.0f; 

            var targetPos = new Vector(targetX, targetY, targetZ);
            float lookAngle = (float)(Math.Atan2(centerPos.Y - targetY, centerPos.X - targetX) * (180.0 / Math.PI));
            var targetRot = new QAngle(0, lookAngle, 0);

            pawn.Teleport(targetPos, targetRot, Vector.Zero);
            FreezePlayer(tPlayer);
        }

        PlayGlobalSound("sounds/jailbreakextras/freeze.vsnd");
        Server.PrintToChatAll($"{Prefix}{ChatColors.Gold}{player.PlayerName}{ChatColors.Default}, T oyuncularini etrafina daire seklinde dizdi ve dondurdu!");
    }

    [ConsoleCommand("css_daireboz", "Daire seklinde dizilip dondurulmus oyunculari cozer")]
    public void Command_DaireBoz(CCSPlayerController? player, CommandInfo info)
    {
        if (player == null || !player.IsValid) return;

        if (!AdminManager.PlayerHasPermissions(player, "@css/generic"))
        {
            player.PrintToChat($"{Prefix}{ChatColors.Red}Bu komutu kullanma yetkiniz yok!");
            return;
        }

        foreach (var index in _frozenPlayers)
        {
            var p = Utilities.GetPlayerFromIndex((int)index);
            if (p != null && p.IsValid && p.PawnIsAlive) UnfreezePlayer(p);
        }

        _frozenPlayers.Clear();
        Server.PrintToChatAll($"{Prefix}{ChatColors.Gold}{player.PlayerName}{ChatColors.Default}, T oyuncularinin buzunu çözdü!");
    }
}
