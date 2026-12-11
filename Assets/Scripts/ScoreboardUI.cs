using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ScoreboardUI : MonoBehaviour
{
    [Header("Team Scores")]
    public TMP_Text redScoreText;
    public TMP_Text blueScoreText;

    public Slider redScoreSlider;
    public Slider blueScoreSlider;

    [Header("Hill Status")]
    public TMP_Text scoreLimitText;
    public TMP_Text hillStatusText;
    public TMP_Text captureStatusText;

    public Slider captureProgressSlider;
    public Image captureProgressFill;

    [Header("Status Colors")]
    public Color neutralColor =
        new Color32(229, 199, 75, 255);

    public Color redColor =
        new Color32(233, 75, 75, 255);

    public Color blueColor =
        new Color32(66, 137, 238, 255);

    public Color contestedColor =
        new Color32(168, 85, 247, 255);

    private void Start()
    {
        redScoreSlider.minValue = 0;
        redScoreSlider.maxValue =
            HillSettings.ScoreToWin;

        blueScoreSlider.minValue = 0;
        blueScoreSlider.maxValue =
            HillSettings.ScoreToWin;

        captureProgressSlider.minValue = 0;
        captureProgressSlider.maxValue = 1;

        scoreLimitText.text =
            "FIRST TO " + HillSettings.ScoreToWin;
    }

    private void Update()
    {
        if (HillManager.Instance == null)
            return;

        HillManager hill = HillManager.Instance;

        UpdateScores(hill);
        UpdateHillStatus(hill);
    }

    private void UpdateScores(HillManager hill)
    {
        redScoreText.text =
            hill.RedScore.ToString();

        blueScoreText.text =
            hill.BlueScore.ToString();

        redScoreSlider.value = hill.RedScore;
        blueScoreSlider.value = hill.BlueScore;
    }

    private void UpdateHillStatus(HillManager hill)
    {
        captureProgressSlider.value =
            hill.CaptureProgress;

        Color statusColor = neutralColor;

        if (hill.IsMatchFinished)
        {
            hillStatusText.text = "MATCH COMPLETE";

            captureStatusText.text =
                TeamManager.GetTeamName(
                    hill.WinningTeam
                ) + " wins!";

            statusColor = GetTeamColor(
                hill.WinningTeam
            );
        }
        else if (hill.IsContested)
        {
            hillStatusText.text = "CONTESTED";

            captureStatusText.text =
                "Scoring paused";

            statusColor = contestedColor;
        }
        else if (
            hill.CapturingTeam != TeamManager.NoTeam)
        {
            string teamName =
    hill.CapturingTeam == TeamManager.RedTeam
        ? "RED"
        : "BLUE";

            hillStatusText.text =
                teamName.ToUpper() + " CAPTURING";

            int percentage = Mathf.FloorToInt(
                hill.CaptureProgress * 100f
            );

            captureStatusText.text =
                "Capture progress: " +
                percentage + "%";

            statusColor = GetTeamColor(
                hill.CapturingTeam
            );
        }
        else if (
            hill.ControllingTeam != TeamManager.NoTeam)
        {
            string teamName =
    hill.ControllingTeam == TeamManager.RedTeam
        ? "RED"
        : "BLUE";

            hillStatusText.text =
                teamName.ToUpper() + " CONTROLLED";

            bool teamPresent =
                (hill.ControllingTeam ==
                    TeamManager.RedTeam &&
                    hill.RedPlayersInside > 0)
                ||
                (hill.ControllingTeam ==
                    TeamManager.BlueTeam &&
                    hill.BluePlayersInside > 0);

            captureStatusText.text =
                teamPresent
                    ? "+1 point per second"
                    : "Hill unoccupied";

            statusColor = GetTeamColor(
                hill.ControllingTeam
            );
        }
        else
        {
            hillStatusText.text = "NEUTRAL";

            captureStatusText.text =
                "Waiting for players";

            statusColor = neutralColor;
        }

        hillStatusText.color = statusColor;

        if (captureProgressFill != null)
        {
            captureProgressFill.color = statusColor;
        }
    }

    private Color GetTeamColor(int team)
    {
        if (team == TeamManager.RedTeam)
            return redColor;

        if (team == TeamManager.BlueTeam)
            return blueColor;

        return neutralColor;
    }
}