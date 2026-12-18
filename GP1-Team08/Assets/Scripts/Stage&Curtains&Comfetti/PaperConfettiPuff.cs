using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PaperConfettiPuff : MonoBehaviour
{
    [Header("Confetti Particle Systems")]
    [Tooltip("Drag all confetti ParticleSystems here (left/right cannons, layers, etc.). If left empty, child ParticleSystems are gathered automatically.")]
    public List<ParticleSystem> confettiSystems = new List<ParticleSystem>();

    [Header("Puff Timing")]
    [Tooltip("Optional delay (in seconds) between firing each system in the list. Keep at 0 to fire all at once.")]
    [Min(0f)] public float staggerDelay = 0f;

    [Tooltip("If true, clears any leftover particles before firing a fresh puff.")]
    public bool clearExistingBeforeFire = true;

    private Coroutine _fireRoutine;

    void Awake()
    {
        if (confettiSystems == null || confettiSystems.Count == 0)
        {
            confettiSystems = new List<ParticleSystem>(GetComponentsInChildren<ParticleSystem>(includeInactive: true));
        }
    }

    [ContextMenu("Fire All Confetti Puffs")]
    public void FireConfetti()
    {
        if (_fireRoutine != null)
        {
            StopCoroutine(_fireRoutine);
            _fireRoutine = null;
        }

        AudioManager.PlaySound(SoundEffectKey.ConfettiPop);

        if (staggerDelay <= 0f || !Application.isPlaying)
        {
            FireAllImmediate();
        }
        else
        {
            _fireRoutine = StartCoroutine(FireStaggeredRoutine());
        }
    }

    public void FireConfettiCannon(int val)
    {
        if (_fireRoutine != null)
        {
            StopCoroutine(_fireRoutine);
            _fireRoutine = null;
        }

        AudioManager.PlaySound(SoundEffectKey.ConfettiPop);

        if (staggerDelay <= 0f || !Application.isPlaying)
        {
            if (val == 1)
            {
                for (int i = 0; i < confettiSystems.Count / 2; i++)
                {
                    ParticleSystem ps = confettiSystems[i];
                    if (ps == null) continue;

                    FireSingle(ps);
                }
            }
            else if (val == -1)
            {
                for (int i = confettiSystems.Count / 2; i < confettiSystems.Count; i++)
                {
                    ParticleSystem ps = confettiSystems[i];
                    if (ps == null) continue;

                    FireSingle(ps);
                }
            }
        }
        else
        {
            _fireRoutine = StartCoroutine(FireStaggeredRoutine());
        }
    }

    public void FireAllImmediate()
    {
        if (confettiSystems == null) return;

        for (int i = 0; i < confettiSystems.Count; i++)
        {
            ParticleSystem ps = confettiSystems[i];
            if (ps == null) continue;

            FireSingle(ps);
        }
    }

    public void StopAllConfetti(bool clearParticles = false)
    {
        if (_fireRoutine != null)
        {
            StopCoroutine(_fireRoutine);
            _fireRoutine = null;
        }

        if (confettiSystems == null) return;

        ParticleSystemStopBehavior stopMode = clearParticles
            ? ParticleSystemStopBehavior.StopEmittingAndClear
            : ParticleSystemStopBehavior.StopEmitting;

        for (int i = 0; i < confettiSystems.Count; i++)
        {
            ParticleSystem ps = confettiSystems[i];
            if (ps == null) continue;
            ps.Stop(true, stopMode);
        }
    }

    private IEnumerator FireStaggeredRoutine()
    {
        for (int i = 0; i < confettiSystems.Count; i++)
        {
            ParticleSystem ps = confettiSystems[i];
            if (ps != null)
                FireSingle(ps);

            if (staggerDelay > 0f && i < confettiSystems.Count - 1)
                yield return new WaitForSeconds(staggerDelay);
        }

        _fireRoutine = null;
    }

    private void FireSingle(ParticleSystem ps)
    {
        if (!ps.gameObject.activeInHierarchy)
            ps.gameObject.SetActive(true);

        if (clearExistingBeforeFire)
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ps.Play(true);
    }
}