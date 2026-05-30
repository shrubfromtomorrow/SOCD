using System;
using System.Security.Permissions;
using BepInEx;
using BepInEx.Logging;
using MonoMod.Cil;
using SOCD;
using UnityEngine;
using Mono.Cecil.Cil;

// Allows access to private members
#pragma warning disable CS0618
[assembly: SecurityPermission(SecurityAction.RequestMinimum, SkipVerification = true)]
#pragma warning restore CS0618

namespace TestMod;

[BepInPlugin("shrub.socd", "SOCD", "0.1.2")]
sealed class Plugin : BaseUnityPlugin
{
    public new static ManualLogSource Logger;
    private static bool IsInit;
    public Config options;
    public static Plugin Instance;
    public static bool Toggled = true;
    private static bool MenuToggle => Plugin.Instance.options.SOCD.Value;

    public void OnEnable()
    {
        Logger = base.Logger;
        options = new Config();
        Instance = this;
        On.RainWorld.OnModsInit += OnModsInit;
    }

    private void OnModsInit(On.RainWorld.orig_OnModsInit orig, RainWorld self)
    {
        orig(self);

        if (IsInit) return;
        IsInit = true;

        try
        {
            IL.Player.checkInput += Player_checkInput;
        }

        catch (Exception e)
        {
            Plugin.Logger.LogError(e);
        }

        MachineConnector.SetRegisteredOI("shrub.socd", options);
    }

    public void Update()
    {
        if (options?.SOCDKey == null) return;
        if (Input.anyKeyDown && Input.GetKeyDown(options.SOCDKey.Value))
        {
            Toggled = !Toggled;
        }
    }

    private static bool prevLeftHeld = false;
    private static bool prevRightHeld = false;
    private static int lastLeftFrame = -1;
    private static int lastRightFrame = -1;

    private static bool prevUpHeld = false;
    private static bool prevDownHeld = false;
    private static int lastUpFrame = -1;
    private static int lastDownFrame = -1;

    private static void Player_checkInput(MonoMod.Cil.ILContext il)
    {
        ILCursor c = new ILCursor(il);

        if (c.TryGotoNext(MoveType.After, x => x.MatchCallOrCallvirt(typeof(RWInput), nameof(RWInput.PlayerInput))))
        {
            c.Index++;
            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate(AlterInputs);
        }
        else
        {
            Plugin.Logger.LogError("Player_checkInput failed to match: " + il);
        }
    }

    public static void AlterInputs(Player p)
    {
        if (!MenuToggle || !Toggled) return;
        var controls = p.room?.game?.rainWorld?.options?.controls[0];
        if (controls == null || controls.recentController.type != Rewired.ControllerType.Keyboard) return;

        bool leftHeld = Input.GetKey(controls.KeyboardLeft);
        bool rightHeld = Input.GetKey(controls.KeyboardRight);
        bool upHeld = Input.GetKey(controls.KeyboardUp);
        bool downHeld = Input.GetKey(controls.KeyboardDown);

        int frame = Time.frameCount;

        // Gotta do this manually because getkeydown might actually be the most useless thing ever written
        if (leftHeld && !prevLeftHeld) lastLeftFrame = frame;
        if (rightHeld && !prevRightHeld) lastRightFrame = frame;
        if (upHeld && !prevUpHeld) lastUpFrame = frame;
        if (downHeld && !prevDownHeld) lastDownFrame = frame;

        prevLeftHeld = leftHeld;
        prevRightHeld = rightHeld;
        prevUpHeld = upHeld;
        prevDownHeld = downHeld;

        int currX = p.input[0].x;
        int currY = p.input[0].y;
        int currDownDiag = p.input[0].downDiagonal;
        float anCurrX = p.input[0].analogueDir.x;
        float anCurrY = p.input[0].analogueDir.y;
        // readabilityminning but performancemaxxing. Basically if opposite held, use the newer input
        p.input[0].x = (leftHeld && rightHeld) ? (lastLeftFrame > lastRightFrame ? -1 : 1) : currX;
        p.input[0].y = (upHeld && downHeld) ? (lastUpFrame > lastDownFrame ? 1 : -1) : currY;
        p.input[0].downDiagonal = (leftHeld && rightHeld || upHeld && downHeld) ? (p.input[0].y == -1 || p.input[0].y == 0 && p.input[0].analogueDir.y < -0.05 ? (p.input[0].x == 0 && Mathf.Abs(p.input[0].analogueDir.x) > 0.05f ? (int)Mathf.Sign(p.input[0].analogueDir.x) : p.input[0].x) : 0) : currDownDiag;
        p.input[0].analogueDir.x = (leftHeld && rightHeld) ? (lastLeftFrame > lastRightFrame ? -1 : 1) : anCurrX;
        p.input[0].analogueDir.y = (upHeld && downHeld) ? (lastUpFrame > lastDownFrame ? 1 : -1) : anCurrY;
    }
}
