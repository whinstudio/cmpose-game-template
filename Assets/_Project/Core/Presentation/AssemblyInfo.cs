using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Kturker.UnityBase.Tests.EditMode")]
[assembly: InternalsVisibleTo("Kturker.UnityBase.Editor.Maintainer")]
// GameSkin.ForTests: the kit's PlayMode tests start from their own skin, not the project's
[assembly: InternalsVisibleTo("Kturker.UnityBase.Tests.PlayMode")]
