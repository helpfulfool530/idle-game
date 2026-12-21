using UnityEngine;

/// <summary>
/// Placeholder so the WebGL build shows something playable.
/// Click to earn coins, buy a generator for passive income, progress saves locally.
/// Replace once the real game design lands.
/// </summary>
public class PlaceholderClicker : MonoBehaviour
{
    const string SaveKey = "placeholder_save_v1";

    double coins;
    int generators;
    float saveTimer;
    GUIStyle big, normal, button;

    double GeneratorCost => 10 * System.Math.Pow(1.15, generators);

    void Awake()
    {
        if (PlayerPrefs.HasKey(SaveKey))
        {
            var parts = PlayerPrefs.GetString(SaveKey).Split('|');
            if (parts.Length == 2)
            {
                double.TryParse(parts[0], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out coins);
                int.TryParse(parts[1], out generators);
            }
        }
    }

    void Update()
    {
        coins += generators * Time.deltaTime;
        saveTimer += Time.deltaTime;
        if (saveTimer > 5f) { Save(); saveTimer = 0f; }
    }

    void OnApplicationPause(bool paused) { if (paused) Save(); }
    void OnApplicationQuit() => Save();

    void Save()
    {
        PlayerPrefs.SetString(SaveKey,
            coins.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + "|" + generators);
        PlayerPrefs.Save();
    }

    void OnGUI()
    {
        float scale = Screen.height / 720f;
        if (big == null)
        {
            big = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            normal = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            button = new GUIStyle(GUI.skin.button);
        }
        big.fontSize = Mathf.RoundToInt(48 * scale);
        normal.fontSize = Mathf.RoundToInt(22 * scale);
        button.fontSize = Mathf.RoundToInt(26 * scale);

        float w = 420 * scale, cx = (Screen.width - w) / 2f, y = Screen.height * 0.2f;
        GUI.Label(new Rect(cx, y, w, 70 * scale), $"{System.Math.Floor(coins):N0} coins", big);
        y += 80 * scale;
        GUI.Label(new Rect(cx, y, w, 30 * scale), $"{generators} / sec", normal);
        y += 50 * scale;
        if (GUI.Button(new Rect(cx, y, w, 70 * scale), "Click (+1)", button)) coins += 1;
        y += 90 * scale;
        GUI.enabled = coins >= GeneratorCost;
        if (GUI.Button(new Rect(cx, y, w, 70 * scale), $"Buy generator ({System.Math.Ceiling(GeneratorCost):N0})", button))
        {
            coins -= GeneratorCost;
            generators++;
        }
        GUI.enabled = true;
        y += 100 * scale;
        GUI.Label(new Rect(cx, y, w, 30 * scale), "Placeholder build. Real game coming soon.", normal);
    }
}
