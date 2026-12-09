using System;
using UnityEngine;
using UnityEngine.AI;

namespace PlayBarn
{
    internal sealed class OfficePatrols : IDisposable
    {
        private static readonly Vector3 WatchPoint = new Vector3(4.55f, 0, 5.40f);
        private static readonly Vector3 Doorstep = new Vector3(4.48f, 0, 0.85f);
        private static readonly Vector3 Inside = new Vector3(4.48f, 0, -1.28f);
        private readonly BarnGame game;
        private readonly OfficeShift night;
        private readonly NoiseSystem noise;
        private readonly Actor[] actors = new Actor[4];
        private readonly HideSpot loftLocker;
        private readonly HideSpot vent;
        internal void CallMiloAway()
        {
            Actor milo = actors[(int)Mascot.Milo];
            if (night.DoorClosed && milo.Intent == Intent.Doorstep && night.Cameras.Channel == 0)
                Resume(milo);
        }

        private float nextThink;
        private float nextMiloWatch = 41f;
        private float nextHollowReaction = 17f;
        private float nextVent = 58f;
        private float ventDeadline = float.PositiveInfinity;
        private const float PipLimit = 125f;
        private float pipUnwatched;

        internal bool VentThreat => !float.IsInfinity(ventDeadline);
        internal float PipPressure => Mathf.Clamp01(pipUnwatched / PipLimit);

        private enum Intent { Route, CheckLocker, Watch, Approach, Doorstep, Enter }

        private sealed class Actor
        {
            internal readonly Animatronic Statue;
            internal readonly NavMeshAgent Agent;
            internal readonly Vector3[] Stops;
            internal readonly float Speed, Sight, Patience;
            internal int Stop;
            internal Intent Intent;
            internal float Until;
            internal bool Waiting;

            internal Actor(Animatronic statue, Vector3[] stops, float speed, float sight, float patience)
            {
                Statue = statue;
                Agent = statue.GetComponent<NavMeshAgent>();
                Stops = stops;
                Speed = speed;
                Sight = sight;
                Patience = patience;
            }
        }

        internal OfficePatrols(BarnGame game, OfficeShift night, HideSpot locker)
        {
            this.game = game;
            this.night = night;
            loftLocker = locker;
            vent = game.World.Hides.Find(spot => spot.Kind == "vent");
            ArcadeAnnex annex = game.World.Annex;
            Add(Mascot.Barnaby, 1.08f, 8f, 4.2f, annex.Point(new Vector3(8, 3.5f, 9.55f)),
                annex.Point(new Vector3(-2, 3.5f, 9.47f)), annex.Point(new Vector3(-12.1f, 3.5f, 9.5f)),
                annex.Point(new Vector3(-16.05f, 3.5f, 8.9f)));
            Add(Mascot.Pip, 1.74f, 13.5f, 0.55f, annex.Point(new Vector3(0, 0, -14.6f)),
                annex.Point(new Vector3(-1.5f, 0, -10.3f)), annex.Point(new Vector3(1.1f, 0, -5.3f)),
                annex.Point(new Vector3(0.2f, 0, -8.0f)));
            Add(Mascot.Hollow, 1.37f, 0f, 8f, new Vector3(13.5f, 0, 27.4f), new Vector3(10.5f, 0, 27.6f),
                new Vector3(21.8f, 0, 20.4f), new Vector3(16.9f, 0, 12.2f),
                new Vector3(8.5f, 0, 7.1f), new Vector3(5.4f, 0, 5.9f));
            Add(Mascot.Milo, 0.74f, 16f, 6.5f, new Vector3(4.2f, 0, 17.4f), new Vector3(6.6f, 0, 17.3f),
                new Vector3(9.1f, 0, 17.9f), new Vector3(10.3f, 0, 15.2f), new Vector3(4.9f, 0, 15.55f));
            noise = game.Noise;
            noise.Heard += Hear;
        }

        private void Add(Mascot id, float speed, float sight, float patience, params Vector3[] points)
        {
            for (int index = 0; index < points.Length; index++)
            {
                if (!NavMesh.SamplePosition(points[index], out NavMeshHit floor, 1.35f, NavMesh.AllAreas))
                    throw new InvalidOperationException($"No office-night patrol floor for {id} at {points[index]}.");
                points[index] = floor.position;
            }
            var node = BarnArt.Node(id.ToString(), game.World.Root, points[0]);
            var statue = node.gameObject.AddComponent<Animatronic>();
            if (!statue.Install(game.World, new MascotPatrol(id, points), 1, office: true))
                throw new InvalidOperationException($"Could not start the office-night patrol for {id}.");
            statue.EnableTorch(id == Mascot.Hollow || id == Mascot.Milo);
            actors[(int)id] = new Actor(statue, points, speed, sight, patience);
        }

        internal Animatronic Statue(Mascot id) => actors[(int)id].Statue;
        internal bool Threatening(Mascot id) => actors[(int)id].Intent >= Intent.Watch;
        internal bool LoftInspectionSeen { get; private set; }

        internal void Tick(float elapsed, float advance)
        {
            Actor pip = actors[(int)Mascot.Pip];
            bool watchingPip = night.TabletUp && night.Powered && night.Cameras.Channel == OfficeCameras.Aisle;
            bool lit = night.Cameras.TorchCovers(pip.Statue.Rig.Face);
            pip.Statue.Rig.SetModelVisible(lit);
            bool freezePip = game.HoldOfficeThreats ? lit : watchingPip;
            if (pip.Agent.isOnNavMesh && pip.Agent.isStopped != freezePip)
                pip.Agent.isStopped = freezePip;
            if (!game.HoldOfficeThreats)
            {
                if (!watchingPip)
                    pipUnwatched += advance;
                if (pipUnwatched >= PipLimit)
                {
                    game.Caught(pip.Statue);
                    return;
                }
                Actor barnaby = actors[(int)Mascot.Barnaby];
                if (VentThreat && elapsed >= ventDeadline)
                {
                    barnaby.Agent.Warp(Inside);
                    game.Caught(barnaby.Statue);
                    return;
                }
                if (!VentThreat && elapsed >= nextVent && barnaby.Agent.isOnNavMesh)
                {
                    ventDeadline = elapsed + 9f;
                    if (vent != null && NavMesh.SamplePosition(vent.SearchPoint, out NavMeshHit entry, 2f, NavMesh.AllAreas))
                    {
                        barnaby.Agent.Warp(entry.position);
                        vent.SetDoor(true);
                    }
                    barnaby.Agent.isStopped = true;
                    barnaby.Statue.Voice.BeginEncounter();
                    game.Audio.Play(BarnCues.DistantMetal, Inside, 0.82f);
                }
            }

            if (elapsed < nextThink)
                return;
            nextThink = elapsed + 0.13f;
            foreach (Actor actor in actors)
            {
                if (actor.Agent.isOnNavMesh && !(VentThreat && actor.Statue.Id == Mascot.Barnaby))
                    Think(actor, elapsed);
                if (!game.IsPlaying)
                    break;
            }
        }

        private void Think(Actor actor, float elapsed)
        {
            Mascot id = actor.Statue.Id;
            if (!game.HoldOfficeThreats && id == Mascot.Milo && actor.Intent == Intent.Route && elapsed >= nextMiloWatch)
            {
                nextMiloWatch = elapsed + (night.Powered ? 63f : 26f);
                Begin(actor, Intent.Watch, WatchPoint, 1.12f, elapsed + 26f);
                return;
            }
            if (actor.Intent == Intent.Route)
            {
                Patrol(actor, elapsed);
                return;
            }
            if (actor.Intent == Intent.CheckLocker)
            {
                if (Arrived(actor))
                {
                    Face(actor, loftLocker.ViewPoint.position);
                    if (actor.Waiting == false)
                    {
                        actor.Waiting = true;
                        actor.Until = elapsed + actor.Patience;
                        LoftInspectionSeen = true;
                        game.Audio.Play("fabric", loftLocker.transform.position, 0.37f);
                    }
                    loftLocker.SetDoor(true);
                }
                if (elapsed >= actor.Until)
                    Resume(actor);
                return;
            }
            if (game.HoldOfficeThreats)
            {
                Resume(actor);
                return;
            }
            if (elapsed >= actor.Until)
            {
                if (actor.Intent == Intent.Doorstep)
                {
                    if (night.DoorClosed)
                        night.ReleaseDoor();
                    Begin(actor, Intent.Enter, Inside, 1.76f, elapsed + 5f);
                }
                else
                    Resume(actor);
                return;
            }
            if (actor.Intent == Intent.Watch && Arrived(actor))
            {
                Face(actor, Doorstep);
                Vector3 eye = actor.Statue.Rig.Face;
                Vector3 opening = Doorstep + Vector3.up * 1.2f;
                if (Vector3.Distance(eye, opening) <= actor.Sight && MascotBrain.Clear(eye, opening))
                {
                    actor.Statue.Voice.BeginEncounter();
                    Begin(actor, Intent.Approach, Doorstep, 1.75f, elapsed + 12f);
                }
            }
            else if (actor.Intent == Intent.Approach && Arrived(actor))
            {
                actor.Intent = Intent.Doorstep;
                actor.Until = elapsed + actor.Patience;
                Face(actor, Inside);
            }
            else if (actor.Intent == Intent.Doorstep && !night.DoorClosed &&
                elapsed >= actor.Until - actor.Patience + 1.35f)
                Begin(actor, Intent.Enter, Inside, 1.76f, elapsed + 4f);
            else if (actor.Intent == Intent.Enter)
            {
                if (night.DoorClosed)
                {
                    if (id == Mascot.Milo)
                        night.ReleaseDoor();
                    else
                        Face(actor, Inside);
                }
                if (!night.DoorClosed && actor.Statue.transform.position.z <= -0.48f)
                    game.Caught(actor.Statue);
            }
        }

        private void Patrol(Actor actor, float elapsed)
        {
            if (!Arrived(actor) || actor.Agent.isStopped)
                return;

            if (actor.Statue.Id == Mascot.Barnaby && actor.Stop == 1 && !actor.Waiting && loftLocker != null &&
                Vector3.Distance(actor.Statue.transform.position, loftLocker.SearchPoint) <= actor.Sight &&
                MascotBrain.Clear(actor.Statue.Rig.Face, loftLocker.SearchPoint + Vector3.up * 0.75f))
            {
                loftLocker.SetDoor(false);
                Begin(actor, Intent.CheckLocker, loftLocker.SearchPoint, actor.Speed, elapsed + 12f);
                return;
            }
            if (!actor.Waiting)
            {
                actor.Waiting = true;
                actor.Until = elapsed + Mathf.Min(actor.Patience * 0.38f, 2.1f);
                return;
            }
            if (elapsed >= actor.Until)
                NextStop(actor);
        }

        private void Hear(NoiseEvent sound)
        {
            Actor hollow = actors[(int)Mascot.Hollow];
            if (game.HoldOfficeThreats || !game.IsPlaying || night.Elapsed < nextHollowReaction ||
                hollow.Intent != Intent.Route || !hollow.Agent.isOnNavMesh || sound.Position.z > 0.3f ||
                sound.Kind != NoiseKind.Door || !night.DoorClosed)
                return;
            Vector3 eye = hollow.Statue.Rig.Face;
            float wallLoss = MascotBrain.Clear(eye, sound.Position) ? 1f : 0.69f;
            if (!NoiseSystem.IsAudible(sound, eye, 28, 3.6f, wallLoss))
                return;
            nextHollowReaction = night.Elapsed + 20f;
            hollow.Statue.Voice.BeginEncounter();
            Begin(hollow, Intent.Approach, Doorstep, 1.65f, night.Elapsed + 32f);
        }

        internal void ResetTestSchedule(float elapsed)
        {
            if (elapsed < nextMiloWatch)
                return;
            nextMiloWatch = elapsed + 41f;
            nextHollowReaction = elapsed;
            nextVent = elapsed + 30f;
        }

        internal bool RepelBarnaby()
        {
            if (!VentThreat)
                return false;
            ventDeadline = float.PositiveInfinity;
            var barnaby = actors[(int)Mascot.Barnaby];
            vent?.SetDoor(false);
            if (barnaby.Agent.isOnNavMesh)
            {
                barnaby.Agent.Warp(barnaby.Stops[0]);
                barnaby.Agent.isStopped = false;
                Resume(barnaby);
            }
            nextVent = night.Elapsed + 49f;
            return true;
        }

        internal void ClearThreats()
        {
            if (VentThreat)
                RepelBarnaby();
            nextVent = night.Elapsed + 30f;
            pipUnwatched = 0;
            foreach (Actor actor in actors)
                if (actor.Intent >= Intent.Watch)
                {
                    actor.Statue.Voice.Silence();
                    Resume(actor);
                }
            nextMiloWatch = Mathf.Max(nextMiloWatch, night.Elapsed + 13f);
            nextHollowReaction = night.Elapsed + 3f;
        }

        private static void Resume(Actor actor)
        {
            actor.Intent = Intent.Route;
            NextStop(actor);
        }

        private static void NextStop(Actor actor)
        {
            actor.Stop = (actor.Stop + 1) % actor.Stops.Length;
            actor.Waiting = false;
            actor.Agent.speed = actor.Speed;
            actor.Agent.SetDestination(actor.Stops[actor.Stop]);
        }

        private static bool Arrived(Actor actor) => !actor.Agent.pathPending &&
            (!actor.Agent.hasPath || actor.Agent.remainingDistance < 0.48f);

        private static void Begin(Actor actor, Intent intent, Vector3 target, float speed, float until)
        {
            if (!NavMesh.SamplePosition(target, out NavMeshHit floor, 1.12f, NavMesh.AllAreas))
            {
                Resume(actor);
                return;
            }
            actor.Intent = intent;
            actor.Waiting = false;
            actor.Until = until;
            actor.Agent.speed = speed;
            actor.Agent.SetDestination(floor.position);
        }

        private static void Face(Actor actor, Vector3 point)
        {
            Vector3 direction = point - actor.Statue.transform.position;
            direction.y = 0;
            if (direction.sqrMagnitude > 0.05f)
                actor.Statue.transform.rotation = Quaternion.LookRotation(direction);
        }

        public void Dispose() => noise.Heard -= Hear;
    }
}
