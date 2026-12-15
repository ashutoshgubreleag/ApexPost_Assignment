using System.Diagnostics.CodeAnalysis;

// SonarQube S6967 asks every action to check ModelState.IsValid. This app does it once, in the global
// ValidationFilter (ApexPost.Utilities/Filters), registered in Composition/WebServiceRegistration.cs.
// Repeating the check in each action would be unreachable code.
[assembly: SuppressMessage("SonarAnalyzer", "S6967", Justification = "ModelState is validated by the global ValidationFilter.", Scope = "namespaceanddescendants", Target = "~N:ApexPost.MVC.Controllers")]
