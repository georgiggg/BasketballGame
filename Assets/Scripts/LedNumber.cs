using UnityEngine;

public class LedNumber : MonoBehaviour
{
    // the 7 bars of each digit, in this order:
    // top, top right, bottom right, bottom, bottom left, top left, middle
    [SerializeField] private Renderer[] tensBars;
    [SerializeField] private Renderer[] onesBars;
    [SerializeField] private Material onMaterial;
    [SerializeField] private Material offMaterial;

    // which of the 7 bars are lit for the numbers 0 to 9
    private string[] digitBars = { "1111110", "0110000", "1101101", "1111001", "0110011",
                                   "1011011", "1011111", "1110000", "1111111", "1111011" };

    public void Show(int number)
    {
        number = Mathf.Clamp(number, 0, 99);
        ShowDigit(tensBars, number / 10);
        ShowDigit(onesBars, number % 10);
    }

    void ShowDigit(Renderer[] bars, int digit)
    {
        for (int i = 0; i < 7; i++)
        {
            if (digitBars[digit][i] == '1')
            {
                bars[i].sharedMaterial = onMaterial;
            }
            else
            {
                bars[i].sharedMaterial = offMaterial;
            }
        }
    }
}
