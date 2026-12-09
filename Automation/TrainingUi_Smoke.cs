using System.Text;
using UnityEngine;
using RestaurantVirtualTraining.UI.TrainingApp;

var sb = new StringBuilder();
var flow = Object.FindAnyObjectByType<TrainingAppFlowController>();
if (flow == null) return "NO_FLOW";

sb.AppendLine("screen=" + flow.CurrentScreen);
sb.AppendLine("session=" + flow.IsSessionActive);

// Main menu -> start training -> module
flow.ShowMainMenu();
sb.AppendLine("afterMain=" + flow.CurrentScreen);
flow.OnClickStartTraining();
sb.AppendLine("afterStart=" + flow.CurrentScreen);
flow.OnSelectModule(TrainingModuleId.NoodleServing);
sb.AppendLine("afterModule=" + flow.CurrentScreen);
flow.OnSelectOrderIndex(0);
sb.AppendLine("afterOrder=" + flow.CurrentScreen + " session=" + flow.IsSessionActive + " module=" + flow.CurrentModule);
flow.PauseSession();
sb.AppendLine("afterPause=" + flow.CurrentScreen + " paused=" + flow.IsPaused);
flow.ResumeSession();
sb.AppendLine("afterResume=" + flow.CurrentScreen + " paused=" + flow.IsPaused);
flow.RequestFinishFromHud();
sb.AppendLine("afterFinish=" + flow.CurrentScreen + " summaryLen=" + (flow.LastResultSummary != null ? flow.LastResultSummary.Length : 0));
flow.OnClickBackToMainMenu();
sb.AppendLine("backMain=" + flow.CurrentScreen);

// Knowledge + instructions
flow.OnClickIngredientKnowledge();
sb.AppendLine("knowledge=" + flow.CurrentScreen);
flow.OnClickInstructions();
sb.AppendLine("instructions=" + flow.CurrentScreen);
flow.ShowMainMenu();

var canvas = GameObject.Find("TrainingUI_Canvas");
sb.AppendLine("canvas=" + (canvas != null) + " active=" + (canvas != null && canvas.activeInHierarchy));
return sb.ToString();
