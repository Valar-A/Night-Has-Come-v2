using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PersonalPuzzleStation : MonoBehaviour
{
    public enum StationId
    {
        MissingStudentYearbook = 0,
        MissingStudentDesk = 1,
        MissingStudentLocker = 2,
        MissingStudentFusePanel = 3,
        PrincipalsSecretMemo = 4,
        PrincipalsSecretFolders = 5,
        PrincipalsSecretKeypad = 6,
        PrincipalsSecretReport = 7,
        ForgottenExamSheet = 8,
        ForgottenExamAnswerKey = 9,
        ForgottenExamTerminal = 10,
        BlackoutChart = 12,
        BlackoutNotice = 13,
        BlackoutSwitches = 14,
        TornPage = 16,
        TornPageMusicBoard = 17,
        TornPageDrawer = 18,
        FinalBorrowerRegister = 20,
        FinalBorrowerLocker = 21,
        FinalBorrowerKiosk = 22,
        MidnightAtlasMap = 24,
        MidnightAtlasEngravings = 25,
        MidnightAtlasTerminal = 26,
        HiddenPhotograph = 28,
        HiddenPhotographSeat = 29,
        HiddenPhotographCabinet = 30,
        FinalAnnouncementSheet = 32,
        FinalAnnouncementPoster = 33,
        FinalAnnouncementControls = 34,
        SilentProjectorSticker = 36,
        SilentProjectorChart = 37,
        SilentProjectorDials = 38
    }

    [SerializeField] private StationId station;
    [SerializeField, Min(0.1f)] private float interactionRadius = 2.4f;

    private static readonly List<PersonalPuzzleStation> ActiveStations = new();

    private void OnEnable() => ActiveStations.Add(this);
    private void OnDisable() => ActiveStations.Remove(this);

    internal static bool TryGet(StationId id, UnityEngine.SceneManagement.Scene scene, out PersonalPuzzleStation result)
    {
        result = null;
        foreach (var candidate in ActiveStations)
        {
            if (candidate.station != id || candidate.gameObject.scene != scene) continue;
            if (result != null)
            {
                result = null;
                return true;
            }

            result = candidate;
        }

        return result != null;
    }

    internal bool IsNear(Transform player)
    {
        return Vector3.Distance(player.position, transform.position) <= interactionRadius;
    }
}
