using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Debug helper. Add it to any object, press Play, and the Console names every TMP text
/// that gets destroyed, and any canvas that still lists destroyed graphics.
/// Remove it when the bug is found.
/// </summary>
[DefaultExecutionOrder(-1000)]
public class UIDestroyWatcher : MonoBehaviour
{
    private TMP_Text[] texts;
    private string[] paths;
    private float nextScan;
    private int scans;

    private void Awake()
    {
        texts = FindObjectsOfType<TMP_Text>(true);
        paths = new string[texts.Length];

        for (int i = 0; i < texts.Length; i++) paths[i] = PathOf(texts[i].transform);

        Debug.Log("UIDestroyWatcher: watching " + texts.Length + " text objects.", this);
    }

    private void Update()
    {
        for (int i = 0; i < texts.Length; i++)
        {
            if (paths[i] != null && texts[i] == null)   // Unity reports a destroyed object as null
            {
                Debug.LogWarning("UIDestroyWatcher: '" + paths[i] + "' was destroyed at " + Time.time.ToString("0.00") + "s.", this);
                paths[i] = null;
            }
        }

        // Look for destroyed graphics still registered with a canvas (5 scans, one per second)
        if (scans < 5 && Time.unscaledTime >= nextScan)
        {
            scans++;
            nextScan = Time.unscaledTime + 1f;
            ScanRegistry();
        }
    }

    private void ScanRegistry()
    {
        foreach (Canvas canvas in FindObjectsOfType<Canvas>(true))
        {
            IList<Graphic> graphics = GraphicRegistry.GetGraphicsForCanvas(canvas);

            int stale = 0;
            for (int i = 0; i < graphics.Count; i++)
            {
                if (graphics[i] == null) stale++;
            }

            if (stale > 0)
            {
                Debug.LogWarning("UIDestroyWatcher: canvas '" + PathOf(canvas.transform) + "' still lists " + stale + " destroyed graphic(s).", canvas);
            }
        }
    }

    private static string PathOf(Transform t)
    {
        string path = t.name;
        while (t.parent != null)
        {
            t = t.parent;
            path = t.name + "/" + path;
        }
        return path;
    }
}