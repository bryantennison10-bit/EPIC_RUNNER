using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Watermelon
{
        public class EnemyBehavior : OppositeMover, ITargetable, ILevelInitable, IClearable, IWeaponPlacementReceiver
        {
            // ...existing code...
        private static readonly int MOVEMENT_SPEED_FLOAT_HASH = Animator.StringToHash("Movement Speed");

        [SerializeField] Animator animator;

        [SerializeField] CharacterGraphicsBehavior characterGraphicsBehavior;
        [SerializeField] Collider enemyCollider;

        [SerializeField] Transform gunHolder;

        [SerializeField] EnemyAnimationCallbackHandler enemyAnimationCallbackHandler;

        [SerializeField] ParticleSystem hitParticle;
        [SerializeField] Renderer enemyRenderer;

        [SerializeField] List<WeaponPlacementData> weaponPlacementData;
        public List<WeaponPlacementData> WeaponPlacementData => weaponPlacementData;

        public EnemyLevelData LevelData { get; private set; }
        private EnemyData enemyData;

        public GameObject GameObject => gameObject;
        public Transform GunHolder => gunHolder;

        public HealthBehavior Health { get; private set; }
        public float Damage { get; private set; }

        private GunBehavior gunBehavior;

        private Coroutine shootingCoroutine;

        private TweenCase overlayCase;
        private TweenCase disablingCase;

        private FloatingTextBehavior floatingText;
        private float lastTimeFloatingText;
        private float flyingDamage;

        private float playerSpawnPositionZ;
        private float aimingRange = 20f;
        
        private bool enemyIsMoving;
        private float enemyMoveSpeed;
        
        private Quaternion targetRotation;
        private float rotationSpeed = 5f;
        
        private bool hasPassedCloseToPlayer = false; // Track if enemy passed close to player

        public void Init(AbstractLevelData data)
        {
            LevelData = (EnemyLevelData)data;

            if (LevelData == null)
            {
                Debug.LogError("You are trying to init EnemyBehavior with the wrong data!");

                return;
            }

            Health = GetComponent<HealthBehavior>();
            Health.Initialise(LevelData.Health);

            Health.ShowOnChange = true;
            Health.HideOnFull = true;

            Damage = LevelData.Damage;

            transform.position = LevelData.Position;
            transform.rotation = Quaternion.Euler(0, 180, 0);

            // Get enemy data from database
            enemyData = LevelController.Database.GetEnemyData(LevelData.Id);

            RegisterMovement();

            // Initialize graphics first  
            if (characterGraphicsBehavior != null)
            {
                characterGraphicsBehavior.Init();
            }

            // Only load gun if enemy can shoot
            if (enemyData != null && enemyData.CanShoot)
            {
                LoadGun();
            }
            else
            {
                if (characterGraphicsBehavior != null)
                    characterGraphicsBehavior.SetShootingPose(null);
            }

            StopShooting();

            if (enemyAnimationCallbackHandler != null)
            {
                enemyAnimationCallbackHandler.Init(this);
            }

            if (disablingCase.ExistsAndActive())
            {
                disablingCase.KillActive();
            }

            playerSpawnPositionZ = LevelController.LevelData.PlayerSpawnPositionZ;
            targetRotation = transform.rotation;

            if (enemyCollider != null)
                enemyCollider.enabled = true;
            
            // Reset state
            hasPassedCloseToPlayer = false;
        }

        private void LoadGun()
        {
            string gunId = LevelData.GunId;
            if(string.IsNullOrEmpty(gunId) || gunId == "none")
            {
                if (characterGraphicsBehavior != null)
                    characterGraphicsBehavior.SetShootingPose(null);

                return;
            }

            gunBehavior = LevelController.SkinsManager.GetGun(gunId);

            if (gunBehavior != null)
            {
                gunBehavior.transform.SetParent(gunHolder);

                bool placedWeapon = false;
                for (int i = 0; i < weaponPlacementData.Count; i++)
                {
                    WeaponPlacementData placementData = weaponPlacementData[i];

                    if (placementData.WeaponId == gunBehavior.GunData.Id)
                    {
                        TransferWeaponData(placementData.WeaponId, gunBehavior.transform);

                        placedWeapon = true;
                        break;
                    }
                }

                if (!placedWeapon)
                {
                    gunBehavior.transform.localPosition = Vector3.zero;
                    gunBehavior.transform.localRotation = Quaternion.identity;
                    gunBehavior.transform.localScale = Vector3.one;
                }

                gunBehavior.RecalculateBulletRange(new List<StatModifier>(), 0.1f);

                if (characterGraphicsBehavior != null)
                    characterGraphicsBehavior.SetShootingPose(gunBehavior.GunData.PoseAnimation);
            }
            else
            {
                if (characterGraphicsBehavior != null)
                    characterGraphicsBehavior.SetShootingPose(null);
            }
        }

        private IEnumerator ShootingCoroutine()
        {
            while (true)
            {
                if (GameController.IsGameplayActive)
                {
                    // Check if player still exists
                    if (PlayerBehavior.Instance != null)
                    {
                        if (characterGraphicsBehavior != null)
                            characterGraphicsBehavior.PlayShootingImpactAnimation();

                        if (gunBehavior != null)
                        {
                            // All enemies target the Humanoid Character (first character)
                            CharacterBehavior targetCharacter = PlayerBehavior.Instance.GetFirstCharacter();
                            if (targetCharacter != null)
                            {
                                Vector3 targetPos = targetCharacter.transform.position;
                                Vector3 directionToTarget = (targetPos - transform.position).normalized;
                                
                                // Set target rotation to face Humanoid Character
                                targetRotation = Quaternion.LookRotation(directionToTarget);
                                
                                // Shoot at Humanoid Character
                                gunBehavior.ShootAtDirection(Damage, directionToTarget, false);
                            }
                        }
                    }
                }

                yield return new WaitForSeconds(1 / LevelData.FireRate);
            }
        }

        public override void SetMoveSpeed(bool isMoving, float moveSpeed)
        {
            this.enemyIsMoving = isMoving;
            this.enemyMoveSpeed = moveSpeed;
            
            // Call parent to update base movement state
            base.SetMoveSpeed(isMoving, moveSpeed);

            if (animator != null)
            {
                // In Classic mode: isMoving = false → enemies idle/shooting (animSpeed = 0)
                // In Sideways mode: isMoving = true → enemies walk (animSpeed = 1)
                float animSpeed = isMoving ? 1 : 0;
                animator.SetFloat(MOVEMENT_SPEED_FLOAT_HASH, animSpeed);
            }
        }

        private new void FixedUpdate()
        {
            if (GameController.IsGameplayActive && enemyIsMoving)
            {
                float speed = enemyMoveSpeed;
                
                // For enemies that can't shoot (like slow mutant), just walk straight toward player
                if (enemyData != null && !enemyData.CanShoot)
                {
                    // Simple forward movement - enemy walks toward player (backward on Z axis)
                    transform.position += Vector3.back * speed * Time.fixedDeltaTime;
                }
                else
                {
                    // Complex movement for shooting enemies
                    if (PlayerBehavior.Instance != null)
                    {
                        CharacterBehavior targetCharacter = PlayerBehavior.Instance.GetFirstCharacter();
                        if (targetCharacter != null)
                        {
                            Vector3 targetPos = targetCharacter.transform.position;
                            float distanceToTarget = Vector3.Distance(transform.position, targetPos);
                            
                            float horizontalDistance = Vector3.Distance(
                                new Vector3(transform.position.x, 0, 0), 
                                new Vector3(targetPos.x, 0, 0)
                            );
                            
                            if (!hasPassedCloseToPlayer && horizontalDistance <= 15f && transform.position.z <= targetPos.z + 15f)
                            {
                                hasPassedCloseToPlayer = true;
                            }
                            
                            bool isBehindPlayer = transform.position.z < targetPos.z - 1f;
                            Vector3 directionToTarget = (targetPos - transform.position).normalized;
                            Vector3 playerForward = Vector3.back;
                            float angle = Vector3.Angle(directionToTarget, playerForward);
                            bool isWithinAngle = angle <= 120f;
                            
                            if (hasPassedCloseToPlayer && !isBehindPlayer && isWithinAngle && distanceToTarget <= 10f)
                            {
                                if (distanceToTarget > 1f)
                                {
                                    transform.position += directionToTarget * speed * Time.fixedDeltaTime;
                                }
                            }
                            else
                            {
                                transform.position += Vector3.back * speed * Time.fixedDeltaTime;
                            }
                        }
                        else
                        {
                            transform.position += Vector3.back * speed * Time.fixedDeltaTime;
                        }
                    }
                    else
                    {
                        transform.position += Vector3.back * speed * Time.fixedDeltaTime;
                    }
                }
            }

            // Only rotate shooting enemies to face player
            if (enemyData != null && enemyData.CanShoot)
            {
                if (PlayerBehavior.Instance != null)
                {
                    CharacterBehavior targetCharacter = PlayerBehavior.Instance.GetFirstCharacter();
                    if (targetCharacter != null)
                    {
                        Vector3 targetPos = targetCharacter.transform.position;
                        Vector3 directionToTarget = (targetPos - transform.position).normalized;
                        targetRotation = Quaternion.LookRotation(directionToTarget);
                    }
                }

                if (transform.rotation != targetRotation)
                {
                    transform.rotation = Quaternion.Lerp(transform.rotation, targetRotation, rotationSpeed * Time.fixedDeltaTime);
                }
            }
        }

        public void GetHit(float damage, Vector3 hitPoint, float gunModifier)
        {
            Health.Subtract(damage);

            if (hitParticle != null) hitParticle.Play();

            if (Health.IsDepleted)
            {
                Die();
            }
            else
            {
                if (enemyRenderer != null && !overlayCase.ExistsAndActive())
                {
                    overlayCase = enemyRenderer.material.DOColor(Shader.PropertyToID("_EmissionColor"), Color.red, 0.15f).SetCustomEasing(Ease.GetCustomEasingFunction("Reversable Bounce")).OnComplete(() => {
                        if (enemyRenderer != null)
                            enemyRenderer.material.SetColor(Shader.PropertyToID("_EmissionColor"), Color.clear);
                    });
                }

                FloatDamageText(damage);
if (characterGraphicsBehavior != null)
                    
                characterGraphicsBehavior.PlayShootingImpactAnimation();
            }
        }

        private void Die()
        {
            if (LevelData.DropType != DropableItemType.None)
            {
                for (int i = 0; i < LevelData.DropItemsCount; i++)
                {
                    Drop.DropItem(new DropData() { amount = (int)LevelData.DropItemValue, currencyType = LevelData.DropCurrencyType, dropType = LevelData.DropType }, transform.position, Vector3.zero, DropFallingStyle.Default);
                }
            }

            RemoveMover();

            StopShooting();

            if (characterGraphicsBehavior != null)
            {
                characterGraphicsBehavior.PlayDyingAnimation();
                characterGraphicsBehavior.DoDeathOverlayColor();
            }

            if (disablingCase.ExistsAndActive())
            {
                disablingCase.KillActive();
            }
            
            disablingCase = transform.DOMove(transform.position.AddToZ(3f), 2f).SetEasing(Ease.Type.QuintOut).OnComplete(() => {
                if (this != null)
                    Clear();
            });

            enemyCollider.enabled = false;

            AudioController.PlaySound(AudioController.AudioClips.screams.GetRandomItem());
            Haptic.Play(Haptic.HAPTIC_LIGHT);
        }

        private void FloatDamageText(float damage)
        {
            if (floatingText != null && Time.time - lastTimeFloatingText < 0.3f)
            {
                flyingDamage += damage;

                string damageText = $"-{Mathf.RoundToInt(flyingDamage * 10f) / 10f}";
                floatingText.SetText(damageText);
            }
            else
            {
                flyingDamage = damage;

                string damageText = $"-{Mathf.RoundToInt(flyingDamage * 10f) / 10f}";
                floatingText = FloatingTextController.SpawnFloatingText("Damage", damageText, transform.position.AddToY(2f), Quaternion.identity, 1.0f, Color.red) as FloatingTextBehavior;
            }

            lastTimeFloatingText = Time.time;
        }

        public void Clear()
        {
            RemoveMover();
            StopShooting();

            if(this != null)
            {
                if (gameObject != null)
                    gameObject.SetActive(false);

                if (gunBehavior != null)
                {
                    gunBehavior.transform.SetParent(PoolManager.DefaultContainer);
                    gunBehavior.gameObject.SetActive(false);
                    gunBehavior = null;
                }

                if (enemyCollider != null)
                    enemyCollider.enabled = true;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (gunBehavior == null) return;
            if (other.GetComponent<TargetDetector>() != null)
            {
                StartShooting();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (gunBehavior == null) return;
            if (other.GetComponent<TargetDetector>() != null)
            {
                StopShooting();
            }
        }

        public void Shoot()
        {
            if (gunBehavior != null) gunBehavior.Shoot(Damage, false);
        }

        public void StartShooting()
        {
            if (shootingCoroutine == null)
            {
                shootingCoroutine = StartCoroutine(ShootingCoroutine());
            }
        }

        public void StopShooting()
        {
            if (this == null) return;

            if (shootingCoroutine != null)
            {
                StopCoroutine(shootingCoroutine);

                shootingCoroutine = null;
            }
        }

        #region Weapon Placement

        public void TransferWeaponData(string weaponId, Transform weaponTransform)
        {
            if (weaponPlacementData == null) weaponPlacementData = new List<WeaponPlacementData>();

            for (int i = 0; i < weaponPlacementData.Count; i++)
            {
                WeaponPlacementData data = weaponPlacementData[i];
                if (data.WeaponId == weaponId)
                {
                    data.Apply(weaponTransform);

                    return;
                }
            }

            weaponPlacementData.Add(new WeaponPlacementData(weaponId, weaponTransform));
        }

        public void SetWeaponData(string weaponId, Transform weaponTransform)
        {
            if (weaponPlacementData == null) weaponPlacementData = new List<WeaponPlacementData>();

            for (int i = 0; i < weaponPlacementData.Count; i++)
            {
                WeaponPlacementData data = weaponPlacementData[i];
                if (data.WeaponId == weaponId)
                {
                    data.SetData(weaponTransform);

                    return;
                }
            }

            weaponPlacementData.Add(new WeaponPlacementData(weaponId, weaponTransform));
        }

        public bool HasWeaponDataChanged(string weaponId, Transform weaponTransform)
        {
            if (weaponPlacementData == null) weaponPlacementData = new List<WeaponPlacementData>();

            for (int i = 0; i < weaponPlacementData.Count; i++)
            {
                WeaponPlacementData data = weaponPlacementData[i];
                if (data.WeaponId == weaponId)
                {
                    return data.HasDataChanged(weaponTransform);
                }
            }

            return true;
        }

        public void CloneWeaponPlacementData(IWeaponPlacementReceiver other)
        {
            if (weaponPlacementData == null) weaponPlacementData = new List<WeaponPlacementData>();
            weaponPlacementData.Clear();

            for (int i = 0; i < other.WeaponPlacementData.Count; i++)
            {
                weaponPlacementData.Add(other.WeaponPlacementData[i].Clone());
            }
        }

        #endregion
    }
}
