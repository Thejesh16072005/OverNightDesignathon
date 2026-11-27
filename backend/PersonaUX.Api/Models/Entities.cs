namespace PersonaUX.Api.Models;

public class UserAccount { public Guid Id {get;set;} public string Name {get;set;}=""; public string Email {get;set;}=""; public string Role {get;set;}="Viewer"; }
public class Persona { public Guid Id {get;set;} public string Name {get;set;}=""; public string Role {get;set;}=""; public string Traits {get;set;}=""; public string Emoji {get;set;}=""; }
public class Journey { public Guid Id {get;set;} public string Name {get;set;}=""; public string Url {get;set;}=""; public string StepsJson {get;set;}="[]"; }
public class TestRun {
 public Guid Id {get;set;} public string JourneyName {get;set;}=""; public string Version {get;set;}=""; public string Status {get;set;}="New"; public int PersonaCount {get;set;} public int Score {get;set;} public int Completion {get;set;} public DateTimeOffset StartedAt {get;set;} public DateTimeOffset? CompletedAt {get;set;} public string ModelMetadata {get;set;}="demo";
 public ICollection<Finding> Findings {get;set;}=[]; public ICollection<ReplayEvent> Events {get;set;}=[]; public ICollection<Screenshot> Screenshots {get;set;}=[];
}
public class Finding { public Guid Id {get;set;} public Guid TestRunId {get;set;} public string ExternalId {get;set;}=""; public string Title {get;set;}=""; public string Severity {get;set;}="Medium"; public string Category {get;set;}="Behavior"; public string Page {get;set;}=""; public string Description {get;set;}=""; public string SuggestedFix {get;set;}=""; public string Status {get;set;}="New"; public double Confidence {get;set;} public ICollection<ReviewComment> Comments {get;set;}=[]; }
public class Screenshot { public Guid Id {get;set;} public Guid TestRunId {get;set;} public string PersonaName {get;set;}=""; public string Url {get;set;}=""; public string AltText {get;set;}=""; public DateTimeOffset CapturedAt {get;set;} }
public class ReplayEvent { public Guid Id {get;set;} public Guid TestRunId {get;set;} public int Sequence {get;set;} public string PersonaName {get;set;}=""; public string Type {get;set;}=""; public string Detail {get;set;}=""; public int OffsetMs {get;set;} public string ScreenshotUrl {get;set;}=""; }
public class VersionSnapshot { public Guid Id {get;set;} public string Name {get;set;}=""; public int Score {get;set;} public int Completion {get;set;} public int FindingsCount {get;set;} public DateTimeOffset CapturedAt {get;set;} }
public class Review { public Guid Id {get;set;} public Guid FindingId {get;set;} public string State {get;set;}="New"; public Guid ReviewerId {get;set;} public DateTimeOffset UpdatedAt {get;set;} }
public class ReviewComment { public Guid Id {get;set;} public Guid FindingId {get;set;} public string Author {get;set;}=""; public string Body {get;set;}=""; public DateTimeOffset CreatedAt {get;set;} }
public class AuditRecord { public Guid Id {get;set;} public string EntityType {get;set;}=""; public string EntityId {get;set;}=""; public string Action {get;set;}=""; public string Actor {get;set;}=""; public DateTimeOffset CreatedAt {get;set;} public string Details {get;set;}="{}"; }
