using SSAM_Server.DTOs.Projects;
using SSAM_Server.Models;

namespace SSAM_Server.Services;

public static class SdlcTemplateCatalog
{
    private const string Gray = "#78716c";
    private const string Blue = "#2563eb";
    private const string Violet = "#7c3aed";
    private const string Green = "#079455";
    private const string Amber = "#d97706";

    private static readonly string[] AllRoles =
    [
        CompanyRoleCodes.ProjectManager,
        CompanyRoleCodes.TechLead,
        CompanyRoleCodes.Ba,
        CompanyRoleCodes.Developer,
        CompanyRoleCodes.Qa
    ];

    private static TemplateStatusDto Status(
        string key,
        string name,
        string category,
        string color,
        string? description = null,
        bool isInitial = false) => new()
        {
            Key = key,
            Name = name,
            Category = category,
            Color = color,
            Description = description,
            IsInitial = isInitial
        };

    private static TemplateTransitionDto Transition(
        string from,
        string to,
        string[] allowedRoleCodes,
        string? commentHint = null) => new()
        {
            From = from,
            To = to,
            AllowedRoleCodes = allowedRoleCodes.ToList(),
            RequireComment = commentHint != null,
            CommentHint = commentHint,
            Condition = null
        };

    private static TemplatePhaseDto Phase3Step(
        string name,
        string description,
        string[] exitCriteria,
        string s1,
        string s2,
        string s3) => new()
        {
            Name = name,
            Description = description,
            ExitCriteria = exitCriteria.ToList(),
            Statuses =
            [
                Status("s1", s1, StatusCategories.Todo, Gray, isInitial: true),
                Status("s2", s2, StatusCategories.InProgress, Blue),
                Status("s3", s3, StatusCategories.Done, Green)
            ],
            Transitions =
            [
                Transition("s1", "s2", AllRoles),
                Transition("s2", "s3", AllRoles),
                Transition("s3", "s2", [CompanyRoleCodes.ProjectManager, CompanyRoleCodes.TechLead, CompanyRoleCodes.Qa], "Lý do mở lại")
            ]
        };

    private static TemplatePhaseDto Phase4Step(
        string name,
        string description,
        string[] exitCriteria,
        string s1,
        string s2,
        string s3,
        string s4,
        string thirdColor = Violet) => new()
        {
            Name = name,
            Description = description,
            ExitCriteria = exitCriteria.ToList(),
            Statuses =
            [
                Status("s1", s1, StatusCategories.Todo, Gray, isInitial: true),
                Status("s2", s2, StatusCategories.InProgress, Blue),
                Status("s3", s3, StatusCategories.InProgress, thirdColor),
                Status("s4", s4, StatusCategories.Done, Green)
            ],
            Transitions =
            [
                Transition("s1", "s2", AllRoles),
                Transition("s2", "s3", AllRoles, "Link PR / Tài liệu kiểm tra"),
                Transition("s3", "s4", [CompanyRoleCodes.Qa, CompanyRoleCodes.TechLead, CompanyRoleCodes.ProjectManager]),
                Transition("s3", "s2", [CompanyRoleCodes.Qa, CompanyRoleCodes.TechLead, CompanyRoleCodes.ProjectManager], "Chi tiết cần chỉnh sửa")
            ]
        };

    public static readonly IReadOnlyList<SdlcTemplateDto> Templates =
    [
        new SdlcTemplateDto
        {
            Method = SdlcMethods.Waterfall,
            Name = "Waterfall",
            Description = "Mô hình Thác nước tuần tự 5 giai đoạn từ đặc tả, thiết kế, lập trình, kiểm thử đến triển khai.",
            PhasesEditable = true,
            Phases =
            [
                Phase3Step("Requirements Analysis", "Thu thập, phân tích và nghiệm thu tài liệu đặc tả SRS/URD", ["DOC_APPROVED", "REQ_SEGMENTED"], "Requirements Drafting", "Requirements Review", "Baseline Signed Off"),
                Phase3Step("System & Architectural Design", "Thiết kế kiến trúc hệ thống, cơ sở dữ liệu và giao diện", ["REQ_LINKED_ISSUES", "ISSUES_DONE"], "High-Level Design", "Detailed Design", "Design Approved"),
                Phase4Step("Implementation & Unit Testing", "Lập trình tính năng theo tài liệu thiết kế và kiểm thử đơn vị", ["ISSUES_DONE"], "Coding Backlog", "In Development", "Code Review", "Unit Tested"),
                Phase4Step("System & Integration Testing", "Kiểm thử tích hợp, kiểm thử hệ thống và đối chiếu ma trận RTM", ["TESTS_PASSED", "RTM_ZERO_STALE"], "Ready for QA", "Testing in Progress", "Bug Fixing", "QA Verified", Amber),
                Phase3Step("Deployment & Maintenance", "Nghiệm thu người dùng (UAT), triển khai môi trường thực tế và bàn giao", ["ISSUES_DONE", "RTM_ZERO_STALE"], "Release Pending", "UAT Verification", "Released")
            ]
        },
        new SdlcTemplateDto
        {
            Method = SdlcMethods.Scrum,
            Name = "Agile Scrum",
            Description = "Sprints cố định 2 tuần, quản trị Product Backlog, Sprint Planning, Daily Standup & Retrospective.",
            PhasesEditable = true,
            Phases =
            [
                Phase3Step("Product Backlog & Discovery", "Khởi tạo tầm nhìn sản phẩm, viết đặc tả URD/User Stories và đồng bộ Figma", ["DOC_APPROVED", "REQ_SEGMENTED"], "Backlog Drafting", "Refinement & Sizing", "Ready for Sprint"),
                Phase3Step("Sprint Planning & Design", "Lập kế hoạch Sprint, bóc tách công việc từ REQ-xx và chốt thiết kế UI", ["REQ_LINKED_ISSUES", "ISSUES_DONE"], "Sprint To Do", "Task Breakdown", "Sprint Committed"),
                Phase4Step("Sprint Execution", "Lập trình, tích hợp liên tục và kiểm thử trong chu kỳ Sprint 2 tuần", ["ISSUES_DONE", "TESTS_PASSED"], "To Do", "In Progress", "In Review / QA", "Done"),
                Phase3Step("Sprint Review & Release", "Demo gói sản phẩm (Increment), rà soát RTM và họp cải tiến (Retrospective)", ["TESTS_PASSED", "RTM_ZERO_STALE"], "Pending Demo", "Stakeholder Review", "Increment Released")
            ]
        },
        new SdlcTemplateDto
        {
            Method = SdlcMethods.Kanban,
            Name = "Kanban",
            Description = "Continuous flow, giới hạn công việc đang làm (WIP limits), tối ưu hoá Lead & Cycle Time.",
            PhasesEditable = true,
            Phases =
            [
                Phase3Step("Specification & Triage", "Tiếp nhận yêu cầu liên tục, phân tích đặc tả và chuẩn bị đầu vào", ["DOC_APPROVED", "REQ_SEGMENTED"], "Inbox / Raw Notes", "Specifying", "Ready to Pull"),
                Phase4Step("Continuous Delivery Flow", "Luồng thực thi công việc liên tục có giới hạn WIP (Work-In-Progress)", ["REQ_LINKED_ISSUES", "ISSUES_DONE"], "Selected for Dev", "In Progress", "Peer Review", "Ready for QA"),
                Phase3Step("Verification & Rollout", "Kiểm thử chất lượng, xác nhận đồng bộ truy xuất RTM và phát hành", ["TESTS_PASSED", "RTM_ZERO_STALE"], "QA Queue", "Verifying", "Shipped")
            ]
        },
        new SdlcTemplateDto
        {
            Method = SdlcMethods.Iterative,
            Name = "Iterative & Incremental",
            Description = "Mô hình Lặp & Tăng dần 4 giai đoạn, mở rộng tính năng qua từng vòng lặp.",
            PhasesEditable = true,
            Phases =
            [
                Phase3Step("Inception & Core Requirements", "Xác định phạm vi tổng thể và đặc tả yêu cầu cốt lõi ban đầu", ["DOC_APPROVED", "REQ_SEGMENTED"], "Scope Drafting", "Baseline Review", "Scope Approved"),
                Phase3Step("Elaboration & Architecture", "Hoàn thiện kiến trúc nền tảng, mô hình dữ liệu và thiết kế giao diện", ["REQ_LINKED_ISSUES", "ISSUES_DONE"], "Architecture To Do", "Prototyping", "Architecture Locked"),
                Phase4Step("Iterative Construction", "Xây dựng và mở rộng tính năng qua từng vòng lặp (Iteration 1, 2, 3...)", ["ISSUES_DONE", "TESTS_PASSED"], "Iteration Backlog", "Constructing", "Integration Check", "Iteration Built"),
                Phase3Step("Transition & Evaluation", "Kiểm thử toàn diện, đồng bộ RTM và bàn giao bản phát hành", ["TESTS_PASSED", "RTM_ZERO_STALE"], "Evaluation Pending", "System Verification", "Transition Complete")
            ]
        },
        new SdlcTemplateDto
        {
            Method = SdlcMethods.VModel,
            Name = "V-Model",
            Description = "Mô hình Chữ V 4 giai đoạn gắn kết đối xứng giữa đặc tả, thiết kế và kiểm thử.",
            PhasesEditable = true,
            Phases =
            [
                Phase3Step("Requirements & Acceptance Plan", "Phân tích đặc tả URD/SRS song song với thiết kế kịch bản nghiệm thu", ["DOC_APPROVED", "REQ_SEGMENTED", "TESTS_PASSED"], "SRS Drafting", "Test Plan Mapping", "V-Gate 1 Signed Off"),
                Phase3Step("System Design & Integration Plan", "Thiết kế kiến trúc, đồng bộ Figma UI và lập kế hoạch kiểm thử tích hợp", ["REQ_LINKED_ISSUES", "ISSUES_DONE"], "System Design", "Interface Mapping", "Design Verified"),
                Phase4Step("Coding & Unit Verification", "Thực thi lập trình mô-đun và kiểm thử đơn vị đối xứng", ["ISSUES_DONE"], "Module Queue", "Coding", "Unit Testing", "Module Verified"),
                Phase3Step("System & Acceptance Testing", "Thực thi kiểm thử hệ thống, nghiệm thu theo RTM và đóng băng phiên bản", ["TESTS_PASSED", "RTM_ZERO_STALE"], "SIT / UAT Queue", "Executing Test Matrix", "V-Model Certified")
            ]
        },
        new SdlcTemplateDto
        {
            Method = SdlcMethods.Spiral,
            Name = "Spiral Model",
            Description = "Mô hình Xoắn ốc 4 giai đoạn chú trọng đánh giá rủi ro và mẫu thử theo từng chu kỳ.",
            PhasesEditable = true,
            Phases =
            [
                Phase3Step("Objective & Requirement Planning", "Xác định mục tiêu vòng xoắn, ràng buộc và đặc tả yêu cầu", ["DOC_APPROVED", "REQ_SEGMENTED"], "Objective Identification", "Spec & Constraint Review", "Objectives Locked"),
                Phase3Step("Risk Analysis & Prototyping", "Đánh giá rủi ro kỹ thuật, tạo mẫu thử (POC) và đồng bộ giao diện Figma", ["REQ_LINKED_ISSUES", "ISSUES_DONE"], "Risk Identification", "POC & UI Prototyping", "Risk Mitigated"),
                Phase4Step("Engineering & Testing", "Phát triển tính năng chính thức và kiểm thử theo kịch bản", ["ISSUES_DONE", "TESTS_PASSED"], "Engineering Backlog", "Building", "Verifying", "Cycle Built"),
                Phase3Step("Customer Evaluation & Next Cycle", "Khách hàng nghiệm thu kết quả vòng xoắn và chốt RTM trước vòng tiếp theo", ["TESTS_PASSED", "RTM_ZERO_STALE"], "Pending Review", "Stakeholder Evaluation", "Cycle Approved")
            ]
        },
        new SdlcTemplateDto
        {
            Method = SdlcMethods.Rad,
            Name = "RAD",
            Description = "Phát triển ứng dụng nhanh 4 giai đoạn với hội thảo JAD, mẫu thử Figma và xây dựng tốc độ cao.",
            PhasesEditable = true,
            Phases =
            [
                Phase3Step("Requirements Planning", "Hội thảo JAD thu thập nhanh yêu cầu nghiệp vụ và bóc tách REQ-xx bằng AI", ["DOC_APPROVED", "REQ_SEGMENTED"], "JAD Notes", "AI Spec Structuring", "Planning Signed Off"),
                Phase3Step("User Design & Figma Prototyping", "Thiết kế mẫu giao diện tương tác liên tục với người dùng qua Figma", ["REQ_LINKED_ISSUES", "ISSUES_DONE"], "Wireframing", "User Feedback Loop", "Prototype Approved"),
                Phase4Step("Rapid Construction", "Phát triển ứng dụng tốc độ cao và sinh bộ kịch bản kiểm thử tự động", ["ISSUES_DONE", "TESTS_PASSED"], "Build Queue", "Rapid Coding", "Continuous QA", "Build Ready"),
                Phase3Step("Cutover & Handover", "Kiểm thử nghiệm thu cuối cùng, đồng bộ RTM và bàn giao vận hành", ["TESTS_PASSED", "RTM_ZERO_STALE"], "Cutover Prep", "Final Verification", "Live / Handed Over")
            ]
        },
        new SdlcTemplateDto
        {
            Method = SdlcMethods.Custom,
            Name = "Custom SDLC",
            Description = "Tuỳ chỉnh linh hoạt thứ tự, tên gọi và điều kiện bắt buộc của từng giai đoạn bàn giao kỹ thuật.",
            PhasesEditable = true,
            Phases =
            [
                Phase3Step("Phase 1: Specification", "Giai đoạn phân tích và phê duyệt tài liệu đặc tả (cho phép đổi tên, thêm hoặc xóa giai đoạn)", ["DOC_APPROVED", "REQ_SEGMENTED"], "To Do", "In Progress", "Done"),
                Phase3Step("Phase 2: Design & Planning", "Giai đoạn thiết kế kỹ thuật và phân rã công việc", ["REQ_LINKED_ISSUES"], "To Do", "In Progress", "Done"),
                Phase4Step("Phase 3: Execution", "Giai đoạn lập trình và hoàn thiện các công việc trong dự án", ["ISSUES_DONE"], "To Do", "In Progress", "In Review", "Done"),
                Phase3Step("Phase 4: QA & Release", "Giai đoạn kiểm thử chất lượng và nghiệm thu truy xuất nguồn gốc", ["TESTS_PASSED", "RTM_ZERO_STALE"], "To Do", "Testing", "Done")
            ]
        }
    ];
}
