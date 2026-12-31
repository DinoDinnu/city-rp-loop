using UnityEngine;
using MobileRP.Jobs;

namespace MobileRP.Jobs
{
    /// <summary>
    /// Simple job manager: holds references to available job stubs and
    /// provides a way to start/stop them. For the vertical slice, only
    /// the taxi job is wired.
    /// </summary>
    public sealed class JobManager : MonoBehaviour
    {
        public static JobManager Instance { get; private set; }

        [Header("Job Stubs")]
        [SerializeField] private TaxiJobStub taxiJob;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            // Auto-find if not assigned
            if (taxiJob == null) taxiJob = FindObjectOfType<TaxiJobStub>();
        }

        /// <summary>Start the taxi job (e.g., from a UI button or NPC interaction).</summary>
        public void StartTaxiJob()
        {
            taxiJob?.StartJob();
        }

        /// <summary>Stop the current taxi job and clean up markers.</summary>
        public void StopTaxiJob()
        {
            taxiJob?.StopJob();
        }

        /// <summary>Check if taxi job is currently active.</summary>
        public bool IsTaxiJobActive()
        {
            return taxiJob != null && taxiJob.IsActive;
        }
    }
}