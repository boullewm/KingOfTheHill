using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public class HillManager : MonoBehaviourPunCallbacks
{
    public static HillManager Instance { get; private set; }

    [Header("Hill Components")]
    [SerializeField] private CircleCollider2D hillCollider;
    [SerializeField] private SpriteRenderer hillSprite;

    [Header("Hill Colors")]
    [SerializeField]
    private Color redColor =
        new Color32(233, 75, 75, 102);

    [SerializeField]
    private Color blueColor =
        new Color32(66, 137, 238, 102);

    [SerializeField]
    private Color contestedColor =
        new Color32(168, 85, 247, 102);

    private Color neutralColor;

    // Current hill state.
    public int ControllingTeam { get; private set; }
    public int CapturingTeam { get; private set; }

    public int RedPlayersInside { get; private set; }
    public int BluePlayersInside { get; private set; }

    public int RedScore { get; private set; }
    public int BlueScore { get; private set; }

    public float CaptureProgress { get; private set; }

    public bool IsContested { get; private set; }
    public bool IsMatchFinished { get; private set; }

    public int WinningTeam { get; private set; }

    private float scoreTimer;
    private float syncTimer;

    private const string HillStateKey = "HillState";

    private void Awake()
    {
        Instance = this;

        if (hillCollider == null)
        {
            hillCollider =
                GetComponent<CircleCollider2D>();
        }

        if (hillSprite == null)
        {
            hillSprite =
                GetComponent<SpriteRenderer>();
        }

        if (hillSprite != null)
        {
            neutralColor = hillSprite.color;

            // Preserve the existing hill transparency.
            redColor.a = neutralColor.a;
            blueColor.a = neutralColor.a;
            contestedColor.a = neutralColor.a;
        }
    }

    private void Start()
    {
        if (!PhotonNetwork.InRoom)
            return;

        if (!LoadRoomState())
        {
            if (PhotonNetwork.IsMasterClient)
            {
                SynchronizeHillState();
            }
        }

        UpdateHillVisual();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        if (!PhotonNetwork.InRoom)
            return;

        if (!PhotonNetwork.IsMasterClient)
            return;

        if (IsMatchFinished)
            return;

        DetectPlayersInsideHill();

        UpdateCapture();

        UpdateScoring();

        UpdateHillVisual();

        syncTimer += Time.deltaTime;

        if (syncTimer >= HillSettings.StateSyncInterval ||
            IsMatchFinished)
        {
            syncTimer = 0f;

            SynchronizeHillState();
        }
    }

    private void DetectPlayersInsideHill()
    {
        RedPlayersInside = 0;
        BluePlayersInside = 0;

        if (hillCollider == null)
            return;

        Vector2 center =
            hillCollider.transform.TransformPoint(
                hillCollider.offset
            );

        Vector3 scale =
            hillCollider.transform.lossyScale;

        float radius =
            hillCollider.radius *
            Mathf.Max(
                Mathf.Abs(scale.x),
                Mathf.Abs(scale.y)
            );

        PlayerHealth[] players =
            FindObjectsByType<PlayerHealth>(
                FindObjectsSortMode.None
            );

        foreach (PlayerHealth player in players)
        {
            if (player.IsDead ||
                player.IsSpawnProtected)
            {
                continue;
            }

            if (player.photonView.Owner == null)
                continue;

            float distance = Vector2.Distance(
                center,
                player.transform.position
            );

            if (distance > radius)
                continue;

            int team = TeamManager.GetTeam(
                player.photonView.Owner
            );

            if (team == TeamManager.RedTeam)
            {
                RedPlayersInside++;
            }
            else if (team == TeamManager.BlueTeam)
            {
                BluePlayersInside++;
            }
        }

        IsContested =
            RedPlayersInside > 0 &&
            BluePlayersInside > 0;
    }

    private void UpdateCapture()
    {
        // Both teams are present.
        // Preserve existing capture progress.
        if (IsContested)
            return;

        int occupyingTeam = TeamManager.NoTeam;

        if (RedPlayersInside > 0)
        {
            occupyingTeam = TeamManager.RedTeam;
        }
        else if (BluePlayersInside > 0)
        {
            occupyingTeam = TeamManager.BlueTeam;
        }

        // Nobody is occupying the hill.
        if (occupyingTeam == TeamManager.NoTeam)
        {
            CapturingTeam = TeamManager.NoTeam;

            CaptureProgress =
                ControllingTeam == TeamManager.NoTeam
                    ? 0f
                    : 1f;

            return;
        }

        // The occupying team already owns the hill.
        if (occupyingTeam == ControllingTeam)
        {
            CapturingTeam = TeamManager.NoTeam;
            CaptureProgress = 1f;

            return;
        }

        // A different team has started capturing.
        if (CapturingTeam != occupyingTeam)
        {
            CapturingTeam = occupyingTeam;
            CaptureProgress = 0f;
        }

        CaptureProgress +=
            Time.deltaTime /
            HillSettings.CaptureDuration;

        CaptureProgress =
            Mathf.Clamp01(CaptureProgress);

        // Capture completed.
        if (CaptureProgress >= 1f)
        {
            ControllingTeam = CapturingTeam;
            CapturingTeam = TeamManager.NoTeam;

            CaptureProgress = 1f;
            scoreTimer = 0f;

            Debug.Log(
                TeamManager.GetTeamName(
                    ControllingTeam
                ) + " captured the hill!"
            );
        }
    }

    private void UpdateScoring()
    {
        if (IsContested ||
            ControllingTeam == TeamManager.NoTeam ||
            CapturingTeam != TeamManager.NoTeam)
        {
            return;
        }

        bool controllingTeamPresent =
            (ControllingTeam == TeamManager.RedTeam &&
             RedPlayersInside > 0)
            ||
            (ControllingTeam == TeamManager.BlueTeam &&
             BluePlayersInside > 0);

        if (!controllingTeamPresent)
            return;

        scoreTimer += Time.deltaTime;

        while (scoreTimer >= HillSettings.ScoreInterval)
        {
            scoreTimer -= HillSettings.ScoreInterval;

            if (ControllingTeam == TeamManager.RedTeam)
            {
                RedScore +=
                    HillSettings.PointsPerInterval;

                RedScore = Mathf.Min(
                    RedScore,
                    HillSettings.ScoreToWin
                );
            }
            else if (
                ControllingTeam == TeamManager.BlueTeam)
            {
                BlueScore +=
                    HillSettings.PointsPerInterval;

                BlueScore = Mathf.Min(
                    BlueScore,
                    HillSettings.ScoreToWin
                );
            }

            CheckScoreLimit();

            if (IsMatchFinished)
                break;
        }
    }

    private void CheckScoreLimit()
    {
        if (RedScore >= HillSettings.ScoreToWin)
        {
            WinningTeam = TeamManager.RedTeam;
            IsMatchFinished = true;
        }
        else if (BlueScore >= HillSettings.ScoreToWin)
        {
            WinningTeam = TeamManager.BlueTeam;
            IsMatchFinished = true;
        }

        if (IsMatchFinished)
        {
            Debug.Log(
                TeamManager.GetTeamName(WinningTeam) +
                " reached the score limit!"
            );
        }
    }

    private void SynchronizeHillState()
    {
        if (!PhotonNetwork.IsMasterClient ||
            !PhotonNetwork.InRoom)
        {
            return;
        }

        object[] state = new object[]
        {
            ControllingTeam,
            CapturingTeam,
            RedPlayersInside,
            BluePlayersInside,
            RedScore,
            BlueScore,
            CaptureProgress,
            IsContested,
            IsMatchFinished,
            WinningTeam,
            scoreTimer
        };

        Hashtable properties = new Hashtable
        {
            { HillStateKey, state }
        };

        PhotonNetwork.CurrentRoom.SetCustomProperties(
            properties
        );
    }

    private bool LoadRoomState()
    {
        if (!PhotonNetwork.InRoom)
            return false;

        if (!PhotonNetwork.CurrentRoom.CustomProperties
            .TryGetValue(HillStateKey, out object value))
        {
            return false;
        }

        if (value is not object[] state ||
            state.Length != 11)
        {
            return false;
        }

        ControllingTeam = (int)state[0];
        CapturingTeam = (int)state[1];

        RedPlayersInside = (int)state[2];
        BluePlayersInside = (int)state[3];

        RedScore = (int)state[4];
        BlueScore = (int)state[5];

        CaptureProgress = (float)state[6];

        IsContested = (bool)state[7];
        IsMatchFinished = (bool)state[8];

        WinningTeam = (int)state[9];

        scoreTimer = (float)state[10];

        UpdateHillVisual();

        return true;
    }

    public override void OnRoomPropertiesUpdate(
        Hashtable propertiesThatChanged)
    {
        // Do not overwrite the Master's live state
        // with older server acknowledgements.
        if (PhotonNetwork.IsMasterClient)
            return;

        if (propertiesThatChanged.ContainsKey(HillStateKey))
        {
            LoadRoomState();
        }
    }

    public override void OnMasterClientSwitched(
        Player newMasterClient)
    {
        if (PhotonNetwork.IsMasterClient)
        {
            LoadRoomState();

            syncTimer = 0f;

            Debug.Log(
                "New Master Client is controlling the hill."
            );
        }
    }

    private void UpdateHillVisual()
    {
        if (hillSprite == null)
            return;

        hillSprite.color = GetHillColor();
    }

    public Color GetHillColor()
    {
        if (IsContested)
            return contestedColor;

        if (CapturingTeam == TeamManager.RedTeam)
            return redColor;

        if (CapturingTeam == TeamManager.BlueTeam)
            return blueColor;

        if (ControllingTeam == TeamManager.RedTeam)
            return redColor;

        if (ControllingTeam == TeamManager.BlueTeam)
            return blueColor;

        return neutralColor;
    }
}