using Kadenz.Core.Pilot;
using Kadenz.Hub;
using Kadenz.Net;
using UnityEngine;

namespace Kadenz.Pilot
{
    /// <summary>
    /// Entry point of the mission scene: shows the cockpit view to the pilot and the engineering deck to
    /// everyone else, and runs the combat on the pilot's machine.
    /// </summary>
    public sealed class MissionView : MonoBehaviour
    {
        private const float ShakeTime = 0.45f;
        private const float ShakeDistance = 0.35f;
        // Further apart than this the ground jumps instead of catching up smoothly.
        private const float MaxScrollError = 15f;
        private const float ScrollCatchUp = 3f;

        [SerializeField] private Camera _pilotCamera;
        [SerializeField] private Camera _deckCamera;
        [Tooltip("How quickly the deck camera catches up with the engineer (1/s).")]
        [SerializeField, Min(0f)] private float _deckFollowSpeed = 7f;
        [Tooltip("How far (m) from the middle of the ship the point the deck camera looks at can be.")]
        [SerializeField] private Vector2 _deckFollowLimits = new Vector2(8f, 9.5f);
        [SerializeField] private PilotInputReader _input;
        [SerializeField] private FieldView _field;
        [SerializeField] private TerrainView _terrain;

        private readonly MissionHud _hud = new MissionHud();
        private MissionLink _link;
        private PilotRunner _runner;
        private Vector3 _pilotCameraHome;
        private Vector3 _deckCameraOffset;
        private Vector3 _deckFocus;
        private bool _hasDeckFocus;
        private float _shakeLeft;
        private float _scroll;

        /// <summary>The simulation while this machine flies the ship, otherwise null.</summary>
        public PilotSim Sim => _runner?.Sim;

        private void Awake()
        {
            _pilotCameraHome = _pilotCamera.transform.position;
            _deckCameraOffset = _deckCamera.transform.position;
            ShowSeat(false);
        }

        private void OnDestroy()
        {
            Unsubscribe();
            PilotCheats.SetSim(null);
        }

        private void Update()
        {
            var session = CrewSession.Current;
            if (session == null || !session.Mission.Info.Running) return;
            Subscribe(session.Mission);

            var isPilot = session.LocalPlayerId == session.LaunchedPilot;
            var flying = isPilot && !session.IsWalking(session.LocalPlayerId);
            ShowSeat(flying);
            if (session.IsSolo && _input.ChangeSeatPressed) session.ChangeSoloSeat();

            if (isPilot) Fly(session, flying);
            else FollowScroll();
            _terrain.Show(_link.Info.Seed, _scroll);
        }

        // After everyone has moved.
        private void LateUpdate()
        {
            FollowEngineer();
            Shake();
        }

        private void FollowEngineer()
        {
            var engineer = CrewPlayer.Local;
            if (engineer == null) return;
            var target = engineer.transform.position;
            target = new Vector3(
                Mathf.Clamp(target.x, -_deckFollowLimits.x, _deckFollowLimits.x), 0f,
                Mathf.Clamp(target.z, -_deckFollowLimits.y, _deckFollowLimits.y));
            _deckFocus = _hasDeckFocus ? Vector3.Lerp(_deckFocus, target, 1f - Mathf.Exp(-_deckFollowSpeed * Time.deltaTime)) : target;
            _hasDeckFocus = true;
        }

        private void Subscribe(MissionLink link)
        {
            if (_link == link) return;
            Unsubscribe();
            _link = link;
            _link.ShipHit += OnShipHit;
            _link.Fired += OnFired;
            _link.CargoCaught += _hud.ShowCargoCaught;
        }

        private void Unsubscribe()
        {
            if (_link == null) return;
            _link.ShipHit -= OnShipHit;
            _link.Fired -= OnFired;
            _link.CargoCaught -= _hud.ShowCargoCaught;
            _link = null;
        }

        private void ShowSeat(bool cockpit)
        {
            if (_pilotCamera.gameObject.activeSelf != cockpit) _pilotCamera.gameObject.SetActive(cockpit);
            if (_deckCamera.gameObject.activeSelf == cockpit) _deckCamera.gameObject.SetActive(!cockpit);
        }

        private void Fly(CrewSession session, bool atTheControls)
        {
            if (_runner == null)
            {
                _runner = new PilotRunner(_link);
                _runner.Stepped += OnStepped;
                PilotCheats.SetSim(_runner.Sim);
            }
            if (session.InMission) _runner.Tick(Time.deltaTime, atTheControls ? _input.Read() : default);
            _scroll = _runner.Sim.ScrollDistance;
            _field.Show(_runner.Sim, _link.Tuning.Pilot);
        }

        private void OnStepped()
        {
            _field.AddBlasts(_runner.Sim.Blasts);
            // The pilot sees their own slots light up at once, not after a trip through the host.
            foreach (var fired in _runner.Sim.Fired) _hud.ShowFired(_link.Tuning.Library.Library, fired.Slot, fired.Tokens, fired.FizzledMask);
        }

        private void OnFired(int slot, string tokens, uint fizzledMask)
        {
            if (_runner == null) _hud.ShowFired(_link.Tuning.Library.Library, slot, tokens, fizzledMask);
        }

        /// <summary>Everyone else moves the ground at the known speed and corrects towards the pilot's reports.</summary>
        private void FollowScroll()
        {
            var status = _link.Status;
            if (status.Outcome == MissionOutcome.Flying) _scroll += _link.Tuning.Pilot.ScrollSpeed * Time.deltaTime;
            var error = status.Scroll - _scroll;
            _scroll += Mathf.Abs(error) > MaxScrollError ? error : error * Mathf.Min(1f, ScrollCatchUp * Time.deltaTime);
        }

        private void OnShipHit(bool absorbed) => _shakeLeft = absorbed ? ShakeTime * 0.4f : ShakeTime;

        private void Shake()
        {
            _shakeLeft = Mathf.Max(0f, _shakeLeft - Time.deltaTime);
            var offset = Random.insideUnitSphere * (ShakeDistance * _shakeLeft / ShakeTime);
            _pilotCamera.transform.position = _pilotCameraHome + offset;
            _deckCamera.transform.position = _deckFocus + _deckCameraOffset + offset;
        }

        private void OnGUI()
        {
            var session = CrewSession.Current;
            if (session == null || _link == null || !_link.Info.Running) return;
            _hud.Draw(_link, _runner?.Sim, !_deckCamera.gameObject.activeSelf);
        }
    }
}
