using UnityEngine;

/// <summary>Demo controller: input, orbit camera and on-screen HUD.</summary>
public class MetaballDemo : MonoBehaviour
{
    private MetaballSystem system;
    private Camera viewCamera;
    private Font uiFont;
    private GUIStyle titleStyle;
    private GUIStyle textStyle;
    private GUIStyle dimStyle;

    private float yaw;
    private float pitch = 0.15f;
    private float distance = 3.4f;
    private bool dragging;
    private Vector2 lastMouse;
    private bool showHelp = true;

    private static readonly string[] PotentialNames =
    {
        "反距离  r / d",
        "反平方  r² / d²",
        "高斯  exp(-d²/2r²)"
    };

    private void Start()
    {
        system = GetComponent<MetaballSystem>();
        viewCamera = Camera.main;
        uiFont = Font.CreateDynamicFontFromOSFont(
            new[] { "Microsoft YaHei", "SimHei", "Arial" }, 16);

        if (viewCamera != null) UpdateCamera();
    }

    private void Update()
    {
        HandleInput();
        HandleCamera();
    }

    private void HandleInput()
    {
        if (Input.GetKeyDown(KeyCode.Space)) system.AddBall();
        if (Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.Delete)) system.RemoveLastBall();

        if (Input.GetKey(KeyCode.LeftArrow))
            system.isoLevel = Mathf.Max(0.01f, system.isoLevel - 0.4f * Time.deltaTime);
        if (Input.GetKey(KeyCode.RightArrow))
            system.isoLevel = Mathf.Min(3f, system.isoLevel + 0.4f * Time.deltaTime);

        if (Input.GetKeyDown(KeyCode.Alpha1)) system.SetPotential(PotentialFunction.InverseDistance);
        if (Input.GetKeyDown(KeyCode.Alpha2)) system.SetPotential(PotentialFunction.InverseSquare);
        if (Input.GetKeyDown(KeyCode.Alpha3)) system.SetPotential(PotentialFunction.Gaussian);

        if (Input.GetKeyDown(KeyCode.R)) system.ResetBalls();
        if (Input.GetKeyDown(KeyCode.H)) showHelp = !showHelp;
        if (Input.GetKeyDown(KeyCode.F11)) Screen.fullScreen = !Screen.fullScreen;
    }

    private void HandleCamera()
    {
        if (viewCamera == null) return;

        if (Input.GetMouseButtonDown(0))
        {
            dragging = true;
            lastMouse = Input.mousePosition;
        }
        if (Input.GetMouseButtonUp(0)) dragging = false;

        if (dragging)
        {
            Vector2 delta = (Vector2)Input.mousePosition - lastMouse;
            lastMouse = Input.mousePosition;
            yaw -= delta.x * 0.35f;
            pitch = Mathf.Clamp(pitch + delta.y * 0.35f, -80f, 80f);
        }

        float scroll = Input.mouseScrollDelta.y;
        if (Mathf.Abs(scroll) > 0.01f)
            distance = Mathf.Clamp(distance - scroll * 0.25f, 1.8f, 8f);

        UpdateCamera();
    }

    private void UpdateCamera()
    {
        float py = pitch * Mathf.Deg2Rad;
        float yw = yaw * Mathf.Deg2Rad;
        Vector3 dir = new Vector3(
            Mathf.Sin(yw) * Mathf.Cos(py),
            Mathf.Sin(py),
            Mathf.Cos(yw) * Mathf.Cos(py));
        viewCamera.transform.position = dir * distance;
        viewCamera.transform.LookAt(Vector3.zero);
    }

    private void InitStyles()
    {
        if (titleStyle != null) return;

        titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 20,
            fontStyle = FontStyle.Bold
        };
        titleStyle.normal.textColor = new Color(0.35f, 0.75f, 1f);
        textStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = false };
        dimStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
        if (uiFont != null)
        {
            titleStyle.font = uiFont;
            textStyle.font = uiFont;
            dimStyle.font = uiFont;
        }
    }

    private void OnGUI()
    {
        InitStyles();

        Rect panel = new Rect(16, 16, 330, showHelp ? 232 : 150);
        GUI.Box(panel, GUIContent.none);
        GUI.Label(new Rect(30, 24, 310, 30), "元球系统  ·  Unity 演示", titleStyle);

        float y = 62;
        GUI.Label(new Rect(30, y, 310, 24), "等值面 (iso)   " + system.isoLevel.ToString("F2") + "     [← / →]", textStyle); y += 26;
        GUI.Label(new Rect(30, y, 310, 24), "元球数量   " + system.Balls.Count + " / " + system.maxBalls + "     [空格 / Backspace]", textStyle); y += 26;
        GUI.Label(new Rect(30, y, 310, 24), "势函数   " + PotentialNames[(int)system.potential] + "     [1 / 2 / 3]", textStyle); y += 26;
        GUI.Label(new Rect(30, y, 310, 24), "三角面片   " + system.TriangleCount + "     网格 " + system.gridSize + "³", textStyle); y += 28;

        if (showHelp)
        {
            GUI.Label(new Rect(30, y, 305, 100),
                "← →  调整等值面      空格  添加元球\n" +
                "Backspace  删除元球   1/2/3  切换势函数\n" +
                "R  重置       鼠标拖拽旋转   滚轮缩放\n" +
                "F11  全屏切换      H  隐藏 / 显示说明", dimStyle);
        }
        else
        {
            GUI.Label(new Rect(30, y, 305, 22), "按 H 显示操作说明", dimStyle);
        }
    }
}
