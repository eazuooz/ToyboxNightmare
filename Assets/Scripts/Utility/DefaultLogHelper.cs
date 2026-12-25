//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework;
using UnityEngine;

namespace UnityGameFramework.Runtime
{
    public class DefaultLogHelper : GameFrameworkLog.ILogHelper
    {
        // 콘솔에서 로그를 더블클릭했을 때 이 파일이 아니라 로그를 남긴 줄이 열리게 한다. Log 의 메서드들도 같다.
        [HideInCallstack]
        public void Log(EGameFrameworkLogLevel level, object message)
        {
            switch (level)
            {
                case EGameFrameworkLogLevel.Debug:
                    Debug.Log(Utility.Text.Format("<color=#888888>{0}</color>", message));
                    break;

                case EGameFrameworkLogLevel.Info:
                    Debug.Log(message.ToString());
                    break;

                case EGameFrameworkLogLevel.Warning:
                    Debug.LogWarning(message.ToString());
                    break;

                case EGameFrameworkLogLevel.Error:
                    Debug.LogError(message.ToString());
                    break;

                default:
                    throw new GameFrameworkException(message.ToString());
            }
        }
    }
}
