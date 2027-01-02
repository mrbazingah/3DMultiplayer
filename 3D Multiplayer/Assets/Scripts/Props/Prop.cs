using System;
using Unity.Netcode;
using UnityEngine;

public class Prop : NetworkBehaviour
{
    [field:SerializeField] public PropType propType { get; private set; }

    public event Action<NetworkObject> Despawned;

    public override void OnNetworkDespawn()
    {
        Despawned?.Invoke(NetworkObject);
    }

    public enum PropType
    {
        None,
        Lantern,
        Campfire,
        SodaCan,
        Books,
        Homeplant_01,
        Homeplant_02,
        Plushie,
        Console_01,
        Tv_01,
        Chair_01,
        Chest,
        Lamp_01,
        TrashCan_01,
        Toiletbrush,
        Toothbrush_01,
        Toothbrush_02,
        Beauty_01,
        Beauty_02,
        Beauty_04,
        Beauty_05,
        Beauty_06,
        Beauty_07,
        Beauty_08,
        Beauty_09,
        Beauty_10,
        HomeSpeaker_01,
        Soup,
        Towel_01,
        Homeplant_07,
        Food_Apple,
        Food_Bread,
        Food_Burger,
        Food_Cooked_Steak,
        Food_Milk_Bottle,
        Food_Oil,
        Food_Pizza,
        Food_Pumpkin,
        Food_Tomato,
        Chair_03,
        Cup_01,
        CuttingPlate,
        HomeLamp_04,
        Homeplant_08,
        KitchenChair_02,
        KitchenFan,
        Pan_01,
        PictureFrame_02,
        Plate_01,
    }
}
