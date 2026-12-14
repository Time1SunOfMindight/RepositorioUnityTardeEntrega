using UnityEngine;
using System.Collections;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.EventSystems;
using StarterAssets;

public sealed class TerraSimpleChemistryPuzzle : MonoBehaviour
{
    public Transform[] molecules;
    public Light activationLight;
    public float interactionDistance = 4.2f;
    [SerializeField] Vector2 approachDirection = Vector2.up;
    public bool IsComplete => complete && !open;
    public bool IsPurified => purified;
    static readonly string[] AtomSymbols = { "H", "O", "C" };
    static readonly string[] Molecules = { "Água (H₂O)", "Dióxido de carbono (CO₂)", "Metano (CH₄)" };
    static readonly int[,] Recipes = { { 2, 1, 0 }, { 0, 2, 1 }, { 4, 0, 1 } };
    readonly int[] selectedAtoms = new int[3];
    ThirdPersonController player;
    StarterAssetsInputs inputs;
    Behaviour follow;
    bool playerWasEnabled, followWasEnabled, lookWasEnabled, cursorWasLocked, cursorWasVisible;
    CursorLockMode cursorWasMode;
    bool open, complete;
    int round;
    Canvas promptCanvas, puzzleCanvas;
    Renderer clueBoardSurface;
    const string GateCode = "143";
    string enteredCode = "";
    bool atPurifierPanel, purifying, purified;
    float completionNotice;
    Renderer chamber;
    Bounds chamberBounds;
    TerraCorrigidaShockArena arena;
    GameObject water;
    Material waterMaterial, redAtomMaterial, blueAtomMaterial;
    Light purifierLight;
    Transform waterColumn;
    readonly Transform[] currents = new Transform[24];
    GameObject codePanel;
    Text prompt, puzzleInstruction, equation, statusText, codeDisplay, codeStatus;
    Button promptButton, exitPuzzleButton;
    static readonly Color PromptGold = new Color(1f, .79f, .26f);
    readonly Button[] answerButtons = new Button[3];
    Button checkMoleculeButton, clearAtomsButton;
    static readonly Color ButtonInk = new Color(.025f, .022f, .017f);

    void Start()
    {
        player = FindAnyObjectByType<ThirdPersonController>();
        if (player) inputs = player.GetComponent<StarterAssetsInputs>();
        BuildPrompt();
        arena = FindAnyObjectByType<TerraCorrigidaShockArena>();
        foreach (var root in gameObject.scene.GetRootGameObjects())
        {
            if (root.name != "Cenário Terra atualizado" && root.name != "Cenario Terra atualizado" && !root.name.StartsWith("purificador.fbx")) continue;
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
            {
                if (renderer.name == "capsula") chamber = renderer;
                if (renderer.name == "polySurface1980") clueBoardSurface = renderer;
            }
            if (chamber && clueBoardSurface) break;
        }
        if (chamber) chamberBounds = chamber.bounds;
        if (clueBoardSurface) BuildClueBoard();
    }

    void Update()
    {
        if (player == null) { player = FindAnyObjectByType<ThirdPersonController>(); if(player)inputs=player.GetComponent<StarterAssetsInputs>(); }
        bool near = IsInFrontOfTable();
        bool nearPurifier = IsNearPurifier();
        if (promptButton)
        {
            bool showPrompt = !open && Time.timeScale > 0 && player && player.enabled && player.Grounded &&
                (near || nearPurifier || Time.time < completionNotice);
            if (promptButton.gameObject.activeSelf != showPrompt)
                promptButton.gameObject.SetActive(showPrompt);
            promptButton.interactable = nearPurifier ? CanEnterCode : near && !complete;
            prompt.text = nearPurifier && purified ? "Purificação concluída · Siga até o templo"
                : Time.time < completionNotice ? "Purificação concluída"
                : nearPurifier && purifying ? "Purificando a água…"
                : nearPurifier && CanEnterCode ? "[ E ]   Digitar senha do purificador"
                : nearPurifier ? "Neutralize as sentinelas primeiro"
                : complete ? "Siga para a plataforma central" : "[ E ]   Abrir puzzle de química";
        }
        AnimateMolecules(near);
        if (!open)
        {
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) TryOpenNearby();
            return;
        }
        if (Keyboard.current == null) return;
        if (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame) ClosePuzzle();
    }

    bool IsInFrontOfTable()
    {
        if (!player) return false;

        Vector3 local = transform.InverseTransformPoint(player.transform.position);
        var offset = new Vector2(local.x, local.z);
        if (local.y < -2.3f || local.y > 1.1f || offset.sqrMagnitude > interactionDistance * interactionDistance)
            return false;

        Vector2 front = approachDirection.sqrMagnitude > .001f ? approachDirection.normalized : Vector2.up;
        float forward = Vector2.Dot(offset, front);
        float sideways = Mathf.Abs(front.x * offset.y - front.y * offset.x);
        return forward >= 1.55f && sideways <= 2f;
    }

    void AnimateMolecules(bool near)
    {
        if (molecules != null)
            for (int i = 0; i < molecules.Length; i++)
                if (molecules[i])
                    molecules[i].Rotate(Vector3.up, Time.unscaledDeltaTime * (25f + i * 9f), Space.Self);
        if (activationLight)
            activationLight.intensity = Mathf.Lerp(activationLight.intensity, near ? 2.6f : .08f, Time.unscaledDeltaTime * 3f);
    }

    void BuildPrompt()
    {
        promptCanvas=CanvasRoot("Interação da mesa química",80);
        promptButton = ButtonUI("[ E ]   ABRIR MESA DE QUÍMICA", promptCanvas.transform,
            Vector2.zero, new Vector2(480, 54), TryOpenNearby);
        var rect = (RectTransform)promptButton.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0);
        rect.anchoredPosition = new Vector2(0, 69);
        prompt = promptButton.GetComponentInChildren<Text>();
        prompt.fontSize = 23;
        prompt.color = PromptGold;
        promptButton.gameObject.SetActive(false);
    }

    void BuildClueBoard()
    {
        // The imported board is a thin panel turned diagonally beside the purifier.
        var normal = new Vector3(.463f, 0, .886f).normalized;
        BuildBoardFace(normal);
        BuildBoardFace(-normal);
    }

    void BuildBoardFace(Vector3 outward)
    {
        var board = new GameObject("Pista na lousa do purificador", typeof(RectTransform), typeof(Canvas));
        var rect = (RectTransform)board.transform;
        rect.SetParent(clueBoardSurface.transform, false);
        rect.SetPositionAndRotation(clueBoardSurface.bounds.center + outward * .34f,
            Quaternion.LookRotation(-outward, Vector3.up));
        var parentScale = clueBoardSurface.transform.lossyScale;
        rect.localScale = new Vector3(.037f / Mathf.Abs(parentScale.x),
            .037f / Mathf.Abs(parentScale.y), .037f / Mathf.Abs(parentScale.z));
        rect.sizeDelta = new Vector2(480, 242);
        board.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

        // Draw only the ink so the actual board surface stays visible.
        var ink = new Color(.055f, .075f, .065f);
        WriteOnBoard(rect, "Ordem do purificador", 72, 48, 30, ink).text = "ORDEM DO PURIFICADOR";
        WriteOnBoard(rect, "Números", 15, 72, 60, ink).text = "4        1        3";
        WriteOnBoard(rect, "Como ler", -59, 66, 28, ink).text =
            "Comece pelo número do meio.\nDepois leia o da esquerda e o da direita.";
    }

    Text WriteOnBoard(Transform parent, string name, float y, float height, int size, Color ink)
    {
        var text = Label(parent, name, new Vector2(0, y), new Vector2(450, height), size, ink, false);
        text.fontStyle = FontStyle.Italic;
        return text;
    }

    bool IsNearPurifier()
    {
        if (!player || !chamber) return false;
        var delta = player.transform.position - chamberBounds.center;
        return delta.x * delta.x + delta.z * delta.z <= 27 * 27 && Mathf.Abs(delta.y) < 32;
    }

    bool CanEnterCode => complete && (!arena || arena.IsCleared) && !purifying && !purified;

    void TryOpenNearby()
    {
        if (IsNearPurifier() && CanEnterCode) OpenInteraction(true);
        else OpenPuzzle();
    }

    public void OpenPuzzle()
    {
        if (!complete && IsInFrontOfTable()) OpenInteraction(false);
    }

    void OpenInteraction(bool purifier)
    {
        if (open || !player || !player.enabled || !player.Grounded || Time.timeScale <= 0 ||
            (inputs && inputs.jump)) return;
        atPurifierPanel = purifier;
        open = true;
        enteredCode = "";
        playerWasEnabled=player.enabled;player.ResetInteractionLocomotion();player.enabled=false;
        if(inputs){lookWasEnabled=inputs.cursorInputForLook;cursorWasLocked=inputs.cursorLocked;inputs.cursorInputForLook=false;inputs.cursorLocked=false;inputs.MoveInput(Vector2.zero);inputs.LookInput(Vector2.zero);}
        follow=Camera.main?Camera.main.GetComponent<SimpleFollowCamera>():null;followWasEnabled=follow&&follow.enabled;if(follow)follow.enabled=false;
        cursorWasMode=Cursor.lockState;cursorWasVisible=Cursor.visible;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        if(!EventSystem.current){var es=new GameObject("EventSystem / puzzle químico",typeof(EventSystem),typeof(InputSystemUIInputModule));}
        if (atPurifierPanel)
        {
            puzzleCanvas = CanvasRoot("Teclado do purificador", 220);
            BuildCodePanel();
        }
        else BuildPuzzleUI();
        RefreshPuzzle();
    }

    void BuildPuzzleUI()
    {
        puzzleCanvas = CanvasRoot("Puzzle / interface", 220);
        var panel = Box("Painel de química", puzzleCanvas.transform, Vector2.zero,
            new Vector2(980, 620), new Color(.042f, .038f, .031f, .97f)).transform;

        Label(panel, "Título", new Vector2(0, 250), new Vector2(900, 55),
            34, PromptGold, true).text = "FILTRAGEM DA ÁGUA";
        puzzleInstruction = Label(panel, "Instrução", new Vector2(0, 165), new Vector2(870, 95),
            27, Color.white, false);
        puzzleInstruction.text = "Use os botões para adicionar átomos. O número pequeno após cada símbolo indica a quantidade. Sem número, use 1.";
        equation = Label(panel, "Conta", new Vector2(0, 65), new Vector2(900, 110),
            36, Color.white, true);
        for (int i = 0; i < answerButtons.Length; i++)
        {
            int atom = i;
            answerButtons[i] = ButtonUI("+ " + AtomSymbols[i], panel, new Vector2(-220 + i * 220, -30),
                new Vector2(175, 58), () => AddAtom(atom));
        }
        clearAtomsButton = ButtonUI("Limpar", panel, new Vector2(-130, -102),
            new Vector2(200, 48), ClearAtoms);
        checkMoleculeButton = ButtonUI("Verificar molécula", panel, new Vector2(130, -102),
            new Vector2(245, 48), CheckMolecule);
        statusText = Label(panel, "Resultado", new Vector2(0, -173), new Vector2(875, 58),
            25, Color.white, false);
        exitPuzzleButton = ButtonUI("Voltar ao jogo", panel, new Vector2(0, -235),
            new Vector2(275, 54), ClosePuzzle);
    }

    void BuildCodePanel()
    {
        codePanel = Box("Senha", puzzleCanvas.transform, Vector2.zero, new Vector2(650, 440),
            new Color(.042f, .038f, .031f, .98f));
        Transform panel = codePanel.transform;
        Label(panel, "Título", new Vector2(0, 168), new Vector2(600, 52), 32, PromptGold, true)
            .text = "SENHA DO PURIFICADOR";
        Label(panel, "Instrução", new Vector2(0, 83), new Vector2(600, 82), 25, Color.white, false)
            .text = "Digite os três números na ordem indicada na lousa ao lado da máquina.";
        codeDisplay = Label(panel, "Dígitos", new Vector2(0, 11), new Vector2(500, 48), 34, Color.white, true);
        for (int i = 0; i < 4; i++)
        {
            int digit = i + 1;
            ButtonUI(digit.ToString(), panel, new Vector2(-171 + i * 114, -54), new Vector2(94, 52),
                () => EnterDigit(digit));
        }
        codeStatus = Label(panel, "Resultado", new Vector2(0, -115), new Vector2(605, 42),
            22, Color.white, false);
        ButtonUI("Apagar", panel, new Vector2(-116, -173), new Vector2(180, 48), () =>
        {
            enteredCode = "";
            codeStatus.text = "";
            RefreshPuzzle();
        });
        ButtonUI("Voltar ao jogo", panel, new Vector2(116, -173), new Vector2(220, 48), ClosePuzzle);
    }

    void EnterDigit(int digit)
    {
        if (!open || !atPurifierPanel || !CanEnterCode) return;
        enteredCode += digit.ToString();
        if (enteredCode.Length == GateCode.Length)
        {
            if (enteredCode == GateCode)
            {
                ClosePuzzle();
                StartCoroutine(PurifyWater());
                return;
            }
            enteredCode = "";
            codeStatus.text = "Senha incorreta. Confira a ordem na lousa.";
        }
        else codeStatus.text = "";
        RefreshPuzzle();
    }

    void RefreshPuzzle()
    {
        if (atPurifierPanel)
        {
            codeDisplay.text = string.Join("   ", enteredCode.PadRight(3, '–').ToCharArray());
            return;
        }
        if (complete)
            puzzleInstruction.text = "Atraia os três golems para dentro do círculo elétrico.";
        equation.text = complete ? "Quando o aviso de choque aparecer, saia do círculo. Use Q para esquivar." :
            $"Molécula {round + 1} de {Molecules.Length} · {Molecules[round]}\nSua montagem: H {selectedAtoms[0]}    O {selectedAtoms[1]}    C {selectedAtoms[2]}";
        foreach (var button in answerButtons) button.gameObject.SetActive(!complete);
        clearAtomsButton.gameObject.SetActive(!complete);
        checkMoleculeButton.gameObject.SetActive(!complete);
        exitPuzzleButton.GetComponentInChildren<Text>().text = complete ? "Abrir porta" : "Voltar ao jogo";
    }

    void AddAtom(int atom)
    {
        if (!open || complete) return;
        selectedAtoms[atom] = Mathf.Min(6, selectedAtoms[atom] + 1);
        statusText.text = "";
        RefreshPuzzle();
    }

    void ClearAtoms()
    {
        System.Array.Clear(selectedAtoms, 0, selectedAtoms.Length);
        statusText.text = "";
        RefreshPuzzle();
    }

    void CheckMolecule()
    {
        if (!open || complete) return;
        for (int atom = 0; atom < selectedAtoms.Length; atom++)
        {
            if (selectedAtoms[atom] == Recipes[round, atom]) continue;
            statusText.text = selectedAtoms[atom] < Recipes[round, atom]
                ? $"Falta adicionar {AtomSymbols[atom]}."
                : $"Há {AtomSymbols[atom]} em excesso. Limpe e monte novamente.";
            return;
        }

        round++;
        complete = round == Molecules.Length;
        if (complete && arena) arena.OpenPuzzleDoor();
        ClearAtoms();
        statusText.text = complete ? "Depois de ler, selecione Abrir porta." : "Molécula correta. Monte a próxima.";
    }

    IEnumerator PurifyWater()
    {
        purifying = true;
        BuildWater();
        var blue = new Color(.04f, .57f, 1f);
        var tint = new MaterialPropertyBlock();
        chamber.GetPropertyBlock(tint);
        if (chamber.sharedMaterial && chamber.sharedMaterial.HasProperty("_BaseColor"))
        {
            Color baseColor = chamber.sharedMaterial.GetColor("_BaseColor");
            tint.SetColor("_BaseColor", new Color(.1f, .66f, 1f, baseColor.a));
        }
        tint.SetColor("_EmissionColor", blue * 1.45f);
        chamber.SetPropertyBlock(tint);

        float duration = 4.2f;
        for (float elapsed = 0; elapsed < duration; elapsed += Time.deltaTime)
        {
            float level = Mathf.SmoothStep(.15f, .88f, elapsed / duration);
            AnimateWater(elapsed, level);
            purifierLight.intensity = Mathf.Lerp(8f, 30f, level) * (1 + .16f * Mathf.Sin(elapsed * 12));
            yield return null;
        }
        var green = new Color(.12f, 1f, .38f);
        tint.SetColor("_BaseColor", new Color(green.r, green.g, green.b, tint.GetColor("_BaseColor").a));
        tint.SetColor("_EmissionColor", green * 1.45f);
        chamber.SetPropertyBlock(tint);
        waterMaterial.color = green;
        blueAtomMaterial.color = green;
        redAtomMaterial.color = green;
        purifierLight.color = green;
        purified = true;
        var templeGate = GameObject.Find("Passagem 3 / verificação do purificador");
        if (templeGate) templeGate.SetActive(false);
        purifying = false;
        completionNotice = Time.time + 6f;
        purifierLight.intensity = 25f;
    }

    void BuildWater()
    {
        water = new GameObject("Água em circulação no purificador");
        water.transform.SetParent(transform, true);
        water.transform.position = chamberBounds.center;
        water.transform.localScale = Vector3.one / transform.lossyScale.x;
        var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
        waterMaterial = new Material(shader) { color = new Color(.055f, .58f, 1f) };
        redAtomMaterial = new Material(shader) { color = new Color(1f, .12f, .16f) };
        blueAtomMaterial = new Material(shader) { color = new Color(.12f, .40f, 1f) };
        var lightObject = new GameObject("Luz da purificação");
        lightObject.transform.SetParent(water.transform, false);
        purifierLight = lightObject.AddComponent<Light>();
        purifierLight.type = LightType.Point;
        purifierLight.color = new Color(.13f, .62f, 1f);
        purifierLight.range = chamberBounds.size.y * 1.3f;
        purifierLight.shadows = LightShadows.None;
        var column = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        column.name = "Volume de água";
        column.transform.SetParent(water.transform, false);
        var columnCollider = column.GetComponent<Collider>();
        columnCollider.enabled = false;
        Destroy(columnCollider);
        var columnSurface = column.GetComponent<Renderer>();
        columnSurface.sharedMaterial = waterMaterial;
        columnSurface.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        waterColumn = column.transform;
        column.SetActive(false);
        for (int i = 0; i < currents.Length; i++)
        {
            var droplet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            droplet.name = "Átomo em circulação";
            droplet.transform.SetParent(water.transform, false);
            var collider = droplet.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            var surface = droplet.GetComponent<Renderer>();
            surface.sharedMaterial = i % 2 == 0 ? redAtomMaterial : blueAtomMaterial;
            surface.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            currents[i] = droplet.transform;
        }
    }

    void AnimateWater(float time, float level)
    {
        float radius = Mathf.Min(chamberBounds.extents.x, chamberBounds.extents.z) * .66f;
        float height = chamberBounds.size.y * .73f;
        float fillHeight = height * (.08f + level * .62f);
        float sway = Mathf.Sin(time * 6) * .07f;
        waterColumn.localPosition = new Vector3(sway * radius, -height * .43f + fillHeight * .5f, 0);
        waterColumn.localScale = new Vector3(radius * (1.3f + sway), fillHeight * .5f, radius * (1.3f - sway));
        waterColumn.localRotation = Quaternion.Euler(sway * 28, time * 35, sway * 38);
        for (int i = 0; i < currents.Length; i++)
        {
            float angle = time * (2.3f + i % 4 * .33f) + i * 2.39996f;
            float layer = Mathf.Repeat(i * .387f + time * (.26f + i % 3 * .08f), 1);
            float spread = radius * (.3f + .56f * Mathf.Sin(layer * Mathf.PI));
            currents[i].localPosition = new Vector3(Mathf.Cos(angle) * spread,
                height * (layer * level - .44f), Mathf.Sin(angle) * spread);
            currents[i].localRotation = Quaternion.Euler(i * 23, -angle * Mathf.Rad2Deg, 31);
            currents[i].localScale = Vector3.one * (.16f + i % 3 * .04f) * radius;
        }
    }

    void LateUpdate()
    {
        if (purified && water) AnimateWater(Time.time, .88f);
    }

    void OnDestroy()
    {
        if (waterMaterial) Destroy(waterMaterial);
        if (redAtomMaterial) Destroy(redAtomMaterial);
        if (blueAtomMaterial) Destroy(blueAtomMaterial);
    }

    void ClosePuzzle()
    {
        if(!open)return;open=false;
        if(player)player.enabled=playerWasEnabled;
        if(inputs){inputs.cursorInputForLook=lookWasEnabled;inputs.cursorLocked=cursorWasLocked;}
        if(follow)follow.enabled=followWasEnabled;
        Cursor.lockState=cursorWasMode;Cursor.visible=cursorWasVisible;
        if(puzzleCanvas)Destroy(puzzleCanvas.gameObject);puzzleCanvas=null;
        if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
    }

    Canvas CanvasRoot(string name,int order){var go=new GameObject(name,typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));var c=go.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=order;var cs=go.GetComponent<CanvasScaler>();cs.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;cs.referenceResolution=new Vector2(1600,900);cs.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;return c;}
    GameObject Box(string name,Transform parent,Vector2 pos,Vector2 size,Color color){var g=new GameObject(name,typeof(RectTransform),typeof(Image));g.transform.SetParent(parent,false);var r=g.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;g.GetComponent<Image>().color=color;return g;}
    Text Label(Transform parent,string name,Vector2 pos,Vector2 size,int fontSize,Color color,bool bold){var g=new GameObject(name,typeof(RectTransform),typeof(Text));g.transform.SetParent(parent,false);var r=g.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;var t=g.GetComponent<Text>();t.font=bold?GameTypography.Title:GameTypography.Body;t.fontSize=fontSize;t.color=color;t.alignment=TextAnchor.MiddleCenter;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;t.raycastTarget=false;return t;}
    Button ButtonUI(string title, Transform parent, Vector2 pos, Vector2 size,
        UnityEngine.Events.UnityAction action)
    {
        var go = new GameObject(title, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;
        var button = go.GetComponent<Button>();
        var surface = go.GetComponent<Image>();
        surface.color = ButtonInk;
        var edge = new GameObject("Moldura dourada", typeof(RectTransform), typeof(SettingsGoldFrame));
        var edgeRect = (RectTransform)edge.transform;
        edgeRect.SetParent(rect, false);
        edgeRect.anchorMin = Vector2.zero;
        edgeRect.anchorMax = Vector2.one;
        edgeRect.offsetMin = edgeRect.offsetMax = Vector2.zero;
        var frame = edge.GetComponent<SettingsGoldFrame>();
        frame.Thickness = 4;
        frame.raycastTarget = false;
        button.targetGraphic = frame;
        var colors = ColorBlock.defaultColorBlock;
        colors.highlightedColor = colors.selectedColor = new Color(1, .94f, .71f);
        colors.pressedColor = new Color(.82f, .64f, .35f);
        colors.disabledColor = new Color(.84f, .76f, .58f, .48f);
        button.colors = colors;
        var label = Label(go.transform, "Texto", Vector2.zero, size, 24, Color.white, true);
        label.text = title;
        button.onClick.AddListener(action);
        return button;
    }

    void OnDisable(){if(open)ClosePuzzle();if(promptCanvas)Destroy(promptCanvas.gameObject);}
}



