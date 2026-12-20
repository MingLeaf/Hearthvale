using Hearthvale.Agents;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Hearthvale.Presentation.Navigation
{
    [DisallowMultipleComponent]
    public sealed class VillageNavMeshLoader : MonoBehaviour
    {
        public const string ResourcePath = "Navigation/VillageNavMesh";

        [SerializeField] private NavMeshSurface surface;

        private NavMeshData _loadedData;
        private bool _loaded;
        private string _initializationError;

        public bool IsLoaded => _loaded && _loadedData != null && surface != null && surface.navMeshData == _loadedData;
        public string InitializationError => _initializationError;
        public NavMeshSurface Surface => surface;
        public NavMeshData LoadedData => _loadedData;

        private void OnEnable()
        {
            TryLoad(out _);
        }

        private void OnDisable()
        {
            Unload();
        }

        public bool TryLoad(out string error)
        {
            if (surface == null)
            {
                surface = GetComponent<NavMeshSurface>();
            }

            if (surface == null)
            {
                return Fail("VillageNavMeshLoader requires a NavMeshSurface on the same object.", out error);
            }

            if (surface.agentTypeID != NpcSimulationPolicy.AgentTypeId)
            {
                return Fail(
                    $"NavMeshSurface agentTypeID must be {NpcSimulationPolicy.AgentTypeId}, actual={surface.agentTypeID}.",
                    out error);
            }

            var data = Resources.Load<NavMeshData>(ResourcePath);
            return TryLoadData(data, out error);
        }

        internal bool TryLoadData(NavMeshData data, out string error)
        {
            if (surface == null)
            {
                surface = GetComponent<NavMeshSurface>();
            }

            if (surface == null)
            {
                return Fail("VillageNavMeshLoader requires a NavMeshSurface on the same object.", out error);
            }

            if (surface.agentTypeID != NpcSimulationPolicy.AgentTypeId)
            {
                return Fail(
                    $"NavMeshSurface agentTypeID must be {NpcSimulationPolicy.AgentTypeId}, actual={surface.agentTypeID}.",
                    out error);
            }

            if (data == null)
            {
                return Fail(
                    $"Local NavMeshData is missing at Resources path '{ResourcePath}'. Run Editor menu 'Tools/Hearthvale/Phase 2/Rebake Local Village NavMesh' or VillageNavMeshBaker.BakeFromCommandLine.",
                    out error);
            }

            surface.RemoveData();
            surface.navMeshData = data;
            surface.AddData();
            var triangulation = NavMesh.CalculateTriangulation();
            if (triangulation.vertices == null || triangulation.vertices.Length == 0 ||
                triangulation.indices == null || triangulation.indices.Length == 0)
            {
                surface.RemoveData();
                surface.navMeshData = null;
                return Fail("Loaded NavMeshData produced no navigation polygons.", out error);
            }

            _loadedData = data;
            _loaded = true;
            _initializationError = null;
            error = null;
            return true;
        }

        public void Unload()
        {
            _loaded = false;
            _loadedData = null;
            if (surface != null)
            {
                surface.RemoveData();
                surface.navMeshData = null;
            }
        }

        private bool Fail(string message, out string error)
        {
            _loaded = false;
            _loadedData = null;
            _initializationError = message;
            if (surface != null)
            {
                surface.RemoveData();
                surface.navMeshData = null;
            }

            error = message;
            return false;
        }
    }
}



