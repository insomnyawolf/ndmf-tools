
// using nadena.dev.ndmf;
// using System.Text;
// using UnityEditor;
// using UnityEngine.UIElements;

// public abstract class DebugInformation : IError
// {
//     public ErrorSeverity Severity => ErrorSeverity.NonFatal;

//     public abstract string Title { get; }
//     public abstract string Description { get; }

//     public string CachedMessage => Message ?? PopulateMessageInternal();

//     protected string Message;

//     protected StringBuilder Sb = new();

//     public virtual void Clear()
//     {
//         Sb.Clear();
//         Message = null;
//     }

//     public VisualElement CreateVisualElement(ErrorReport report)
//     {
//         var container = CreateFoldout();

//         var sv = new ScrollView(ScrollViewMode.VerticalAndHorizontal);

//         sv.style.height = new Length(90, LengthUnit.Percent);

//         sv.Add(CreateContent());

//         container.Add(sv);

//         container.Add(CopyToClipboardButton());

//         return container;
//     }

//     private Foldout CreateFoldout()
//     {
//         var fo = new Foldout()
//         {
//             text = Title,
//         };

//         fo.style.maxHeight = new Length(128, LengthUnit.Pixel);

//         return fo;
//     }

//     private TextField CreateContent()
//     {
//         var fo = new TextField()
//         {
//             isReadOnly = true,
//             multiline = true,
//             value = CachedMessage,
//         };

//         return fo;
//     }

//     private Button CopyToClipboardButton()
//     {
//         var bt = new Button()
//         {
//             text = "Copy Message",
//         };

//         bt.clicked += CopyText;

//         return bt;
//     }

//     private void CopyText()
//     {
//         var res = $"{Title}\n\n{CachedMessage}";

//         EditorGUIUtility.systemCopyBuffer = res;
//     }

//     public void AddReference(ObjectReference obj)
//     {
//         //throw new System.NotImplementedException();
//     }

//     public string ToMessage()
//     {
//         return CachedMessage;
//     }

//     public string PopulateMessageInternal()
//     {
//         Message = PopulateMessage();

//         return Message;
//     }

//     public abstract string PopulateMessage();
// }

// public static class StringBuilderExtensions
// {
//     public static StringBuilder AppendDepth(this StringBuilder sb, string message, int depth = 0)
//     {
//         return sb.Append('\t', depth).AppendLine(message);
//     }
// }