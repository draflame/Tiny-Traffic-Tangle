using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TTT.Gameplay.Boosters
{
    public static class RoutineGuard
    {
        public static IEnumerator Run(IEnumerator root, Action<Exception> failed)
        {
            var stack = new Stack<IEnumerator>(); stack.Push(root);
            try
            {
                while (stack.Count > 0)
                {
                    var routine = stack.Peek(); bool next; object current = null;
                    Exception error = null;
                    try { next = routine.MoveNext(); if (next) current = routine.Current; }
                    catch (Exception exception) { next = false; error = exception; }
                    if (error != null) { failed(error); yield break; }
                    if (!next) { (stack.Pop() as IDisposable)?.Dispose(); continue; }
                    if (current is IEnumerator nested && !(current is CustomYieldInstruction)) stack.Push(nested);
                    else yield return current;
                }
            }
            finally { while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose(); }
        }
    }
}
