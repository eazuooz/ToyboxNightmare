//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnityGameFramework.Runtime
{
    public static class GameEntry
    {
        private static readonly GameFrameworkLinkedList<GameFrameworkComponent> mGameFrameworkComponents = new GameFrameworkLinkedList<GameFrameworkComponent>();

        internal const int GAME_FRAMEWORK_SCENE_ID = 0;

        public static T GetComponentOrNull<T>() where T : GameFrameworkComponent
        {
            return (T)GetComponentOrNull(typeof(T));
        }

        public static GameFrameworkComponent GetComponentOrNull(Type type)
        {
            LinkedListNode<GameFrameworkComponent> current = mGameFrameworkComponents.First;
            while (current != null)
            {
                if (current.Value.GetType() == type)
                {
                    return current.Value;
                }

                current = current.Next;
            }

            return null;
        }

        public static GameFrameworkComponent GetComponentOrNull(string typeName)
        {
            LinkedListNode<GameFrameworkComponent> current = mGameFrameworkComponents.First;
            while (current != null)
            {
                Type type = current.Value.GetType();
                if (type.FullName == typeName || type.Name == typeName)
                {
                    return current.Value;
                }

                current = current.Next;
            }

            return null;
        }

        public static void Shutdown(EShutdownType shutdownType)
        {
            Log.Info("Shutdown Game Framework ({0})...", shutdownType);
            BaseComponent baseComponent = GetComponentOrNull<BaseComponent>();
            if (baseComponent != null)
            {
                baseComponent.Shutdown();
                baseComponent = null;
            }

            mGameFrameworkComponents.Clear();

            if (shutdownType == EShutdownType.None)
            {
                return;
            }

            if (shutdownType == EShutdownType.Restart)
            {
                SceneManager.LoadScene(GAME_FRAMEWORK_SCENE_ID);
                return;
            }

            if (shutdownType == EShutdownType.Quit)
            {
                Application.Quit();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                return;
            }
        }

        // 에디터에서 Domain Reload 를 끄면 static 목록이 다음 Play 까지 남는다. 그대로 두면 파괴된
        // 컴포넌트가 자리를 차지해 새 컴포넌트가 전부 "already exist" 로 거부된다.
        // SubsystemRegistration 은 첫 씬의 Awake 보다 먼저 불린다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void resetOnPlay()
        {
            mGameFrameworkComponents.Clear();
        }

        internal static void RegisterComponent(GameFrameworkComponent gameFrameworkComponent)
        {
            if (gameFrameworkComponent == null)
            {
                Log.Error("Game Framework component is invalid.");
                return;
            }

            Type type = gameFrameworkComponent.GetType();

            LinkedListNode<GameFrameworkComponent> current = mGameFrameworkComponents.First;
            while (current != null)
            {
                if (current.Value.GetType() == type)
                {
                    Log.Error("Game Framework component type '{0}' is already exist.", type.FullName);
                    return;
                }

                current = current.Next;
            }

            mGameFrameworkComponents.AddLast(gameFrameworkComponent);
        }
    }
}
