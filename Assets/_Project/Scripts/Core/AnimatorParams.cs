using System.Collections.Generic;
using UnityEngine;

namespace FantasyGame.Core
{
    /// <summary>
    /// Safe wrapper around an optional Animator: parameters that don't exist in the controller
    /// (or a missing Animator) are silently skipped, so scripts work before any animations are made.
    /// </summary>
    public class AnimatorParams
    {
        readonly Animator animator;
        readonly HashSet<int> known = new HashSet<int>();

        public AnimatorParams(Animator animator)
        {
            this.animator = animator;
            if (animator == null || animator.runtimeAnimatorController == null) return;
            foreach (var p in animator.parameters) known.Add(p.nameHash);
        }

        public bool Has(string name) => known.Contains(Animator.StringToHash(name));

        public void SetFloat(string name, float value)
        {
            int hash = Animator.StringToHash(name);
            if (known.Contains(hash)) animator.SetFloat(hash, value);
        }

        public void SetBool(string name, bool value)
        {
            int hash = Animator.StringToHash(name);
            if (known.Contains(hash)) animator.SetBool(hash, value);
        }

        public void SetTrigger(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            int hash = Animator.StringToHash(name);
            if (known.Contains(hash)) animator.SetTrigger(hash);
        }

        public void ResetTrigger(string name)
        {
            int hash = Animator.StringToHash(name);
            if (known.Contains(hash)) animator.ResetTrigger(hash);
        }
    }
}
