using System;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Mirror;
using UnityEngine;

namespace SecretZoneViewer {

    /*
     * This script enables the Big Walk secret zone
     * 
     * These are assumptions from reading the function names and disassembled code, but I believe:
     * 
     * The forbidden orb item is meant to make all players drop their items and teleport them to the orb
     * 
     * The large flashlight combined with football item is meant to crash your game.
     * It has a boolean named causeInfiniteLoop
     * It has a function named CallRecursive
     * My guess is House House devs tricked each other into clicking it to be funny.. but maybe there's a  practical use to causing infinite loops?
     * 
     */

[BepInPlugin("markviews.SecretZoneViewer", "Secret Zone Viewer", "1.0.0")]
public class SecretZoneViewer : BasePlugin {

    private static GameObject zone;
    private static bool pending = true;

    public override void Load() {
        var harmony = new Harmony("markviews.SecretZoneViewer");
        harmony.Patch(AccessTools.Method(typeof(SecretZoneController), "Awake"), prefix: new HarmonyMethod(typeof(SecretZoneViewer), nameof(SkipAwake)));
        harmony.Patch(AccessTools.Method(typeof(WorldManager), "Update"), postfix: new HarmonyMethod(typeof(SecretZoneViewer), nameof(Tick)));
    }

    // skip the awake function, that's the thing that deletes the zone
    private static bool SkipAwake(SecretZoneController __instance) { zone = __instance.gameObject; return false; }

    // wait for player to load in the world to do things
    private static void Tick() {
        if (!pending || NetworkClient.localPlayer == null) return;
        pending = false;
        
        // turn things on
        string[] objects = {
            "",
            "Positioner/Corpse talking",
            "Positioner/AdditionalCorpses/Corpses/Corpse talking (1)",
            "Positioner/AdditionalCorpses/Corpses/Corpse talking (2)",
            "Positioner/AdditionalCorpses/Corpses/Corpse talking (3)",
            "Positioner/AdditionalCorpses/Corpses/Corpse talking (4)",
            "Positioner/AdditionalCorpses/Corpses/Corpse talking (5)",
            "Positioner/AdditionalCorpses/Corpses/Corpse talking (6)",
            "Positioner/AdditionalCorpses/Corpses/Corpse talking (7)",
            "Positioner/AdditionalCorpses/Corpses/Corpse talking (8)",
            "Positioner/AdditionalCorpses/Corpses/Corpse talking (9)",
            "Positioner/AdditionalCorpses/Corpses/Corpse talking (10)",
            "Positioner/AdditionalCorpses/Corpses/Corpse talking (11)",
            "Positioner/FixedRadio/ham-radio/ham-radio",
            "Positioner/FixedRadio/ham-radio/microphone-desktop-Button",
            "Positioner/LookChangeProp/LookChangeKernal/footy",
            "Positioner/LookChangeProp/LookChangeKernal/torch",
        };
        foreach (string path in objects) {
            Transform t = path == "" ? zone.transform : zone.transform.Find(path);
            if (t == null) continue;
            for (Transform up = t; up != null; up = up.parent) up.gameObject.SetActive(true);
        }

        // scoot the ham radio over so it's not on top of the other radio
        zone.transform.Find("Positioner/FixedRadio/ham-radio").position = new Vector3(878.165f, -44.169f, 908.5605f);

        // fix items missing NetworkIdentity
        foreach (Component c in zone.GetComponentsInChildren(Il2CppInterop.Runtime.Il2CppType.Of<NetworkIdentity>(), true)) {
            NetworkIdentity id = c != null ? c.TryCast<NetworkIdentity>() : null;
            if (id == null || id.netId != 0) continue;
            try { NetworkServer.Spawn(id.gameObject); } catch (Exception) { }
        }

        // fix items missing PropAudioReferences
        Prop[] props = zone.GetComponentsInChildren<Prop>(true);
        PropAudioReferences donor = null;
        foreach (Prop p in props) if (p != null && p.propAudio != null) { donor = p.propAudio; break; }
        foreach (Prop p in props) if (p != null && p.propAudio == null) { p.propAudio = donor; }

        // teleport player
        Transform to = zone.transform.Find("Positioner/TeleportSecretZone");
        NetworkClient.localPlayer.GetComponent<PlayerCharacter>().grease.Teleport(to);
    }

}

}
