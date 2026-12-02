using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class FuseInteractiontest : MonoBehaviour
{
    [SerializeField] private FuseboxTest fusebox;
    [SerializeField] private PowerManager powerManager;

    [SerializeField] private TextMeshPro fuseInvText;

    [SerializeField] private TextMeshPro A1;
    [SerializeField] private TextMeshPro A2;
    [SerializeField] private TextMeshPro A3;
    [SerializeField] private TextMeshPro B1;
    [SerializeField] private TextMeshPro B2;
    [SerializeField] private TextMeshPro B3;
    [SerializeField] private TextMeshPro C1;
    [SerializeField] private TextMeshPro C2;
    [SerializeField] private TextMeshPro C3;
    [SerializeField] private TextMeshPro D1;
    [SerializeField] private TextMeshPro D2;
    [SerializeField] private TextMeshPro D3;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        UpdateFuseSlotColor(powerManager.GetZonePower("A1"), A1);
        UpdateFuseSlotColor(powerManager.GetZonePower("A2"), A2);
        UpdateFuseSlotColor(powerManager.GetZonePower("A3"), A3);
        UpdateFuseSlotColor(powerManager.GetZonePower("B1"), B1);
        UpdateFuseSlotColor(powerManager.GetZonePower("B2"), B2);
        UpdateFuseSlotColor(powerManager.GetZonePower("B3"), B3);
        UpdateFuseSlotColor(powerManager.GetZonePower("C1"), C1);
        UpdateFuseSlotColor(powerManager.GetZonePower("C2"), C2);
        UpdateFuseSlotColor(powerManager.GetZonePower("C3"), C3);
        UpdateFuseSlotColor(powerManager.GetZonePower("D1"), D1);
        UpdateFuseSlotColor(powerManager.GetZonePower("D2"), D2);
        UpdateFuseSlotColor(powerManager.GetZonePower("D3"), D3);
    }

    // Update is called once per frame
    void Update()
    {
        UpdateFuseInventoryText(fusebox.storedFuses);

        UpdateFuseSlotColor(powerManager.GetZonePower("A1"), A1);
        UpdateFuseSlotColor(powerManager.GetZonePower("A2"), A2);
        UpdateFuseSlotColor(powerManager.GetZonePower("A3"), A3);
        UpdateFuseSlotColor(powerManager.GetZonePower("B1"), B1);
        UpdateFuseSlotColor(powerManager.GetZonePower("B2"), B2);
        UpdateFuseSlotColor(powerManager.GetZonePower("B3"), B3);
        UpdateFuseSlotColor(powerManager.GetZonePower("C1"), C1);
        UpdateFuseSlotColor(powerManager.GetZonePower("C2"), C2);
        UpdateFuseSlotColor(powerManager.GetZonePower("C3"), C3);
        UpdateFuseSlotColor(powerManager.GetZonePower("D1"), D1);
        UpdateFuseSlotColor(powerManager.GetZonePower("D2"), D2);
        UpdateFuseSlotColor(powerManager.GetZonePower("D3"), D3);
    }

    public void UpdateFuseInventoryText(int fuseCount)
    {
        fuseInvText.text = "Fuses: " + fuseCount.ToString();
    }

    public void UpdateFuseSlotColor(PowerObject.PowerStates isPowered, TextMeshPro slotText)
    {
        switch (isPowered)
        {
            case PowerObject.PowerStates.Powered:
                slotText.color = Color.green;
                break;
            default:
                slotText.color = Color.red;
                break;
        }
    }
}
