using UnityEngine;
using MobileRP.Jobs;

namespace MobileRP.Jobs
{
    /// <summary>
    /// Job manager: holds references to available jobs and
    /// provides a way to start/stop them. Supports taxi, mechanic, delivery, and shopkeeper jobs.
    /// </summary>
    public sealed class JobManager : MonoBehaviour
    {
        public static JobManager Instance { get; private set; }

        /// <summary>True while any job is active.</summary>
        public bool HasActiveJob => IsAnyJobActive();

        /// <summary>Identifier of the active job type, or empty when idle.</summary>
        public string ActiveJobType
        {
            get
            {
                if (IsTaxiJobActive()) return "taxi";
                if (IsMechanicJobActive()) return "mechanic";
                if (IsDeliveryJobActive()) return "delivery";
                if (IsShopkeeperJobActive()) return "shopkeeper";
                return string.Empty;
            }
        }

        /// <summary>Serialized progress metadata for save/load.</summary>
        public string CurrentJobId { get; set; } = string.Empty;
        public int CurrentJobProgress { get; set; }
        public string[] CompletedJobIds { get; set; } = new string[0];

        /// <summary>Opaque job-specific state for save/load; job components currently keep state in memory.</summary>
        public string GetActiveJobDataJson() => "{}";

        /// <summary>Restores an active job by type after loading a save.</summary>
        public void SetActiveJob(string jobType, string jobDataJson)
        {
            if (string.IsNullOrEmpty(jobType)) return;
            string key = jobType.ToLowerInvariant();
            StopAllJobs();
            CurrentJobId = key;
            if (key.Contains("taxi")) StartTaxiJob();
            else if (key.Contains("mechanic")) StartMechanicJob();
            else if (key.Contains("delivery")) StartDeliveryJob();
            else if (key.Contains("shopkeeper")) StartShopkeeperJob();
        }

        [Header("Jobs")]
        [SerializeField] private TaxiJob taxiJob;
        [SerializeField] private MechanicJob mechanicJob;
        [SerializeField] private DeliveryJob deliveryJob;
        [SerializeField] private ShopkeeperJob shopkeeperJob;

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
            if (taxiJob == null) taxiJob = FindObjectOfType<TaxiJob>();
            if (mechanicJob == null) mechanicJob = FindObjectOfType<MechanicJob>();
            if (deliveryJob == null) deliveryJob = FindObjectOfType<DeliveryJob>();
            if (shopkeeperJob == null) shopkeeperJob = FindObjectOfType<ShopkeeperJob>();
        }

        // ===== Taxi Job =====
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

        /// <summary>Get total earnings from the current taxi shift.</summary>
        public int GetTaxiEarnings()
        {
            return taxiJob != null ? taxiJob.TotalEarnings : 0;
        }

        /// <summary>Get trips completed in the current taxi shift.</summary>
        public int GetTaxiTripsCompleted()
        {
            return taxiJob != null ? taxiJob.TripsCompleted : 0;
        }

        // ===== Mechanic Job =====
        /// <summary>Start the mechanic job.</summary>
        public void StartMechanicJob()
        {
            mechanicJob?.StartJob();
        }

        /// <summary>Stop the current mechanic job.</summary>
        public void StopMechanicJob()
        {
            mechanicJob?.StopJob();
        }

        /// <summary>Check if mechanic job is currently active.</summary>
        public bool IsMechanicJobActive()
        {
            return mechanicJob != null && mechanicJob.IsActive;
        }

        /// <summary>Get total earnings from the current mechanic shift.</summary>
        public int GetMechanicEarnings()
        {
            return mechanicJob != null ? mechanicJob.TotalEarnings : 0;
        }

        /// <summary>Get vehicles repaired in the current mechanic shift.</summary>
        public int GetVehiclesRepaired()
        {
            return mechanicJob != null ? mechanicJob.VehiclesRepaired : 0;
        }

        // ===== Delivery Job =====
        /// <summary>Start the delivery job.</summary>
        public void StartDeliveryJob()
        {
            deliveryJob?.StartJob();
        }

        /// <summary>Stop the current delivery job.</summary>
        public void StopDeliveryJob()
        {
            deliveryJob?.StopJob();
        }

        /// <summary>Check if delivery job is currently active.</summary>
        public bool IsDeliveryJobActive()
        {
            return deliveryJob != null && deliveryJob.IsActive;
        }

        /// <summary>Get total earnings from the current delivery shift.</summary>
        public int GetDeliveryEarnings()
        {
            return deliveryJob != null ? deliveryJob.TotalEarnings : 0;
        }

        /// <summary>Get deliveries completed in the current delivery shift.</summary>
        public int GetDeliveriesCompleted()
        {
            return deliveryJob != null ? deliveryJob.DeliveriesCompleted : 0;
        }

        // ===== Shopkeeper Job =====
        /// <summary>Start the shopkeeper job.</summary>
        public void StartShopkeeperJob()
        {
            shopkeeperJob?.StartJob();
        }

        /// <summary>Stop the current shopkeeper job.</summary>
        public void StopShopkeeperJob()
        {
            shopkeeperJob?.StopJob();
        }

        /// <summary>Check if shopkeeper job is currently active.</summary>
        public bool IsShopkeeperJobActive()
        {
            return shopkeeperJob != null && shopkeeperJob.IsActive;
        }

        /// <summary>Get total earnings from the current shopkeeper shift.</summary>
        public int GetShopkeeperEarnings()
        {
            return shopkeeperJob != null ? shopkeeperJob.TotalEarnings : 0;
        }

        /// <summary>Get customers served in the current shopkeeper shift.</summary>
        public int GetCustomersServed()
        {
            return shopkeeperJob != null ? shopkeeperJob.CustomersServed : 0;
        }

        // ===== Generic =====
        /// <summary>Stop all active jobs.</summary>
        public void StopAllJobs()
        {
            StopTaxiJob();
            StopMechanicJob();
            StopDeliveryJob();
            StopShopkeeperJob();
        }

        /// <summary>Check if any job is currently active.</summary>
        public bool IsAnyJobActive()
        {
            return IsTaxiJobActive() || IsMechanicJobActive() || IsDeliveryJobActive() || IsShopkeeperJobActive();
        }
    }
}