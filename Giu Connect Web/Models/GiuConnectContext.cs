using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace Giu_Connect_Web.Models;

public partial class GiuConnectContext : DbContext
{
    public GiuConnectContext()
    {
    }

    public GiuConnectContext(DbContextOptions<GiuConnectContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AgendaItem> AgendaItems { get; set; }

    public virtual DbSet<Application> Applications { get; set; }

    public virtual DbSet<ApplicationDocument> ApplicationDocuments { get; set; }

    public virtual DbSet<CompanyRep> CompanyReps { get; set; }

    public virtual DbSet<CooperationAgreement> CooperationAgreements { get; set; }

    public virtual DbSet<Course> Courses { get; set; }

    public virtual DbSet<CourseEquivalency> CourseEquivalencies { get; set; }

    public virtual DbSet<Department> Departments { get; set; }

    public virtual DbSet<Faculty> Faculties { get; set; }

    public virtual DbSet<Field> Fields { get; set; }

    public virtual DbSet<FundingOpportunity> FundingOpportunities { get; set; }

    public virtual DbSet<GeneralMoU> GeneralMoUs { get; set; }

    public virtual DbSet<Giu> Gius { get; set; }

    public virtual DbSet<GiuAcademic> GiuAcademics { get; set; }

    public virtual DbSet<GiuParticipate> GiuParticipates { get; set; }

    public virtual DbSet<Interview> Interviews { get; set; }

    public virtual DbSet<Interviewer> Interviewers { get; set; }

    public virtual DbSet<MobAgrSemester> MobAgrSemesters { get; set; }

    public virtual DbSet<Mobility> Mobilities { get; set; }

    public virtual DbSet<MobilityAgreement> MobilityAgreements { get; set; }

    public virtual DbSet<MobilityProgram> MobilityPrograms { get; set; }

    public virtual DbSet<Notification> Notifications { get; set; }

    public virtual DbSet<OppLanguageReq> OppLanguageReqs { get; set; }

    public virtual DbSet<OppRelevantDate> OppRelevantDates { get; set; }

    public virtual DbSet<Opportunity> Opportunities { get; set; }

    public virtual DbSet<Participation> Participations { get; set; }

    public virtual DbSet<PartnerDepartment> PartnerDepartments { get; set; }

    public virtual DbSet<PartnerProfessor> PartnerProfessors { get; set; }

    public virtual DbSet<PartnerProgram> PartnerPrograms { get; set; }

    public virtual DbSet<PartnerUniversity> PartnerUniversities { get; set; }

    public virtual DbSet<Person> People { get; set; }

    public virtual DbSet<PpParticipate> PpParticipates { get; set; }

    public virtual DbSet<ProfessorVisit> ProfessorVisits { get; set; }

    public virtual DbSet<Program> Programs { get; set; }

    public virtual DbSet<ProgramParticipation> ProgramParticipations { get; set; }

    public virtual DbSet<ProjectDeadline> ProjectDeadlines { get; set; }

    public virtual DbSet<ResearchAgreement> ResearchAgreements { get; set; }

    public virtual DbSet<ResearchArea> ResearchAreas { get; set; }

    public virtual DbSet<ResearchOutput> ResearchOutputs { get; set; }

    public virtual DbSet<ResearchProject> ResearchProjects { get; set; }

    public virtual DbSet<ShortProgram> ShortPrograms { get; set; }

    public virtual DbSet<Skill> Skills { get; set; }

    public virtual DbSet<Student> Students { get; set; }

    public virtual DbSet<StudentInterest> StudentInterests { get; set; }

    public virtual DbSet<ThesisTopic> ThesisTopics { get; set; }

    public virtual DbSet<TopicProvider> TopicProviders { get; set; }

    public virtual DbSet<University> Universities { get; set; }

    public virtual DbSet<VisitOutcome> VisitOutcomes { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=Giu_Connect;Trusted_Connection=True;");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AgendaItem>(entity =>
        {
            entity.HasKey(e => new { e.VisitId, e.SeqNo }).HasName("PK__Agenda_I__33EC150AD88844A5");

            entity.ToTable("Agenda_Item");

            entity.Property(e => e.VisitId).HasColumnName("visit_id");
            entity.Property(e => e.SeqNo).HasColumnName("seq_no");
            entity.Property(e => e.ActivityType)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("activity_type");
            entity.Property(e => e.Audience)
                .HasMaxLength(100)
                .IsUnicode(false)
                .HasColumnName("audience");
            entity.Property(e => e.DateTime)
                .HasColumnType("datetime")
                .HasColumnName("date_time");
            entity.Property(e => e.Location)
                .HasMaxLength(100)
                .IsUnicode(false)
                .HasColumnName("location");
            entity.Property(e => e.Title)
                .HasMaxLength(200)
                .IsUnicode(false)
                .HasColumnName("title");

            entity.HasOne(d => d.Visit).WithMany(p => p.AgendaItems)
                .HasForeignKey(d => d.VisitId)
                .HasConstraintName("FK__Agenda_It__visit__58D1301D");
        });

        modelBuilder.Entity<Application>(entity =>
        {
            entity.HasKey(e => e.AppId).HasName("PK__Applicat__6F8A0A34FEA680E3");

            entity.ToTable("Application");

            entity.HasIndex(e => new { e.StudentId, e.OppId }, "UQ__Applicat__F8AD3810D059688F").IsUnique();

            entity.Property(e => e.AppId).HasColumnName("app_id");
            entity.Property(e => e.AppDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnName("app_date");
            entity.Property(e => e.DecisionDate)
                .HasDefaultValueSql("(NULL)")
                .HasColumnName("decision_date");
            entity.Property(e => e.Info)
                .HasMaxLength(500)
                .IsUnicode(false)
                .HasColumnName("info");
            entity.Property(e => e.OppId).HasColumnName("opp_id");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasDefaultValue("Pending")
                .HasColumnName("status");
            entity.Property(e => e.StudentId).HasColumnName("student_id");

            entity.HasOne(d => d.Opp).WithMany(p => p.Applications)
                .HasForeignKey(d => d.OppId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Applicati__opp_i__1AD3FDA4");

            entity.HasOne(d => d.Student).WithMany(p => p.Applications)
                .HasForeignKey(d => d.StudentId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Applicati__stude__19DFD96B");
        });

        modelBuilder.Entity<ApplicationDocument>(entity =>
        {
            entity.HasKey(e => new { e.AppId, e.DocType }).HasName("PK__Applicat__034DCE77716E27AE");

            entity.ToTable("Application_Document");

            entity.Property(e => e.AppId).HasColumnName("app_id");
            entity.Property(e => e.DocType)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("doc_type");
            entity.Property(e => e.FileRef)
                .HasMaxLength(300)
                .IsUnicode(false)
                .HasColumnName("file_ref");
            entity.Property(e => e.UploadDate).HasColumnName("upload_date");

            entity.HasOne(d => d.App).WithMany(p => p.ApplicationDocuments)
                .HasForeignKey(d => d.AppId)
                .HasConstraintName("FK__Applicati__app_i__1EA48E88");
        });

        modelBuilder.Entity<CompanyRep>(entity =>
        {
            entity.HasKey(e => e.PersonId).HasName("PK__Company___543848DF577810D6");

            entity.ToTable("Company_Rep");

            entity.Property(e => e.PersonId)
                .ValueGeneratedNever()
                .HasColumnName("person_id");
            entity.Property(e => e.CompanyName)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("company_name");
            entity.Property(e => e.Location)
                .HasMaxLength(100)
                .IsUnicode(false)
                .HasColumnName("location");
            entity.Property(e => e.Position)
                .HasMaxLength(100)
                .IsUnicode(false)
                .HasColumnName("position");
            entity.Property(e => e.Sector)
                .HasMaxLength(100)
                .IsUnicode(false)
                .HasColumnName("sector");

            entity.HasOne(d => d.Person).WithOne(p => p.CompanyRep)
                .HasForeignKey<CompanyRep>(d => d.PersonId)
                .HasConstraintName("FK__Company_R__perso__5DCAEF64");
        });

        modelBuilder.Entity<CooperationAgreement>(entity =>
        {
            entity.HasKey(e => e.AgreementId).HasName("PK__Cooperat__A476FBDF5D1D69D5");

            entity.ToTable("Cooperation_Agreement");

            entity.Property(e => e.AgreementId).HasColumnName("agreement_id");
            entity.Property(e => e.CoordinatorId).HasColumnName("coordinator_id");
            entity.Property(e => e.EndDate).HasColumnName("end_date");
            entity.Property(e => e.PartnerUniId).HasColumnName("partner_uni_id");
            entity.Property(e => e.Scope)
                .HasMaxLength(500)
                .IsUnicode(false)
                .HasColumnName("scope");
            entity.Property(e => e.StartDate).HasColumnName("start_date");
            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasDefaultValue("Active")
                .HasColumnName("status");
            entity.Property(e => e.Title)
                .HasMaxLength(200)
                .IsUnicode(false)
                .HasColumnName("title");

            entity.HasOne(d => d.Coordinator).WithMany(p => p.CooperationAgreements)
                .HasForeignKey(d => d.CoordinatorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Cooperati__coord__72C60C4A");

            entity.HasOne(d => d.PartnerUni).WithMany(p => p.CooperationAgreements)
                .HasForeignKey(d => d.PartnerUniId)
                .HasConstraintName("FK__Cooperati__partn__71D1E811");
        });

        modelBuilder.Entity<Course>(entity =>
        {
            entity.HasKey(e => e.CourseId).HasName("PK__Course__8F1EF7AE6968C01D");

            entity.ToTable("Course");

            entity.HasIndex(e => e.Code, "UQ__Course__357D4CF99BDBD58E").IsUnique();

            entity.Property(e => e.CourseId).HasColumnName("course_id");
            entity.Property(e => e.Code)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasColumnName("code");
            entity.Property(e => e.CreditHours).HasColumnName("credit_hours");
            entity.Property(e => e.Level).HasColumnName("level");
            entity.Property(e => e.ProgramId).HasColumnName("program_id");
            entity.Property(e => e.Title)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("title");

            entity.HasOne(d => d.Program).WithMany(p => p.Courses)
                .HasForeignKey(d => d.ProgramId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Course__program___300424B4");

            entity.HasMany(d => d.Courses).WithMany(p => p.PrereqCourses)
                .UsingEntity<Dictionary<string, object>>(
                    "Prerequisite",
                    r => r.HasOne<Course>().WithMany()
                        .HasForeignKey("CourseId")
                        .HasConstraintName("FK__Prerequis__cours__27F8EE98"),
                    l => l.HasOne<Course>().WithMany()
                        .HasForeignKey("PrereqCourseId")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK__Prerequis__prere__28ED12D1"),
                    j =>
                    {
                        j.HasKey("CourseId", "PrereqCourseId").HasName("PK__Prerequi__06CA206B70D4D9F7");
                        j.ToTable("Prerequisite");
                        j.IndexerProperty<int>("CourseId").HasColumnName("course_id");
                        j.IndexerProperty<int>("PrereqCourseId").HasColumnName("prereq_course_id");
                    });

            entity.HasMany(d => d.PrereqCourses).WithMany(p => p.Courses)
                .UsingEntity<Dictionary<string, object>>(
                    "Prerequisite",
                    r => r.HasOne<Course>().WithMany()
                        .HasForeignKey("PrereqCourseId")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK__Prerequis__prere__28ED12D1"),
                    l => l.HasOne<Course>().WithMany()
                        .HasForeignKey("CourseId")
                        .HasConstraintName("FK__Prerequis__cours__27F8EE98"),
                    j =>
                    {
                        j.HasKey("CourseId", "PrereqCourseId").HasName("PK__Prerequi__06CA206B70D4D9F7");
                        j.ToTable("Prerequisite");
                        j.IndexerProperty<int>("CourseId").HasColumnName("course_id");
                        j.IndexerProperty<int>("PrereqCourseId").HasColumnName("prereq_course_id");
                    });
        });

        modelBuilder.Entity<CourseEquivalency>(entity =>
        {
            entity.HasKey(e => new { e.PartId, e.HostCourseTitle }).HasName("PK__Course_E__17BAA051F264B9B3");

            entity.ToTable("Course_Equivalency");

            entity.Property(e => e.PartId).HasColumnName("part_id");
            entity.Property(e => e.HostCourseTitle)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("host_course_title");
            entity.Property(e => e.ApprovalStatus)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasDefaultValue("Pending")
                .HasColumnName("approval_status");
            entity.Property(e => e.GiuCourseId).HasColumnName("giu_course_id");
            entity.Property(e => e.HostCredits)
                .HasColumnType("decimal(4, 1)")
                .HasColumnName("host_credits");
            entity.Property(e => e.TransferredCredits)
                .HasColumnType("decimal(4, 1)")
                .HasColumnName("transferred_credits");

            entity.HasOne(d => d.GiuCourse).WithMany(p => p.CourseEquivalencies)
                .HasForeignKey(d => d.GiuCourseId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Course_Eq__giu_c__498EEC8D");

            entity.HasOne(d => d.Part).WithMany(p => p.CourseEquivalencies)
                .HasForeignKey(d => d.PartId)
                .HasConstraintName("FK__Course_Eq__part___489AC854");
        });

        modelBuilder.Entity<Department>(entity =>
        {
            entity.HasKey(e => e.DeptId).HasName("PK__Departme__DCA65974E2C9873A");

            entity.ToTable("Department");

            entity.Property(e => e.DeptId).HasColumnName("dept_id");
            entity.Property(e => e.Description)
                .HasMaxLength(500)
                .IsUnicode(false)
                .HasColumnName("description");
            entity.Property(e => e.FacultyId).HasColumnName("faculty_id");
            entity.Property(e => e.Name)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("name");

            entity.HasOne(d => d.Faculty).WithMany(p => p.Departments)
                .HasForeignKey(d => d.FacultyId)
                .HasConstraintName("FK__Departmen__facul__267ABA7A");
        });

        modelBuilder.Entity<Faculty>(entity =>
        {
            entity.HasKey(e => e.FacultyId).HasName("PK__Faculty__7B00413C0B81ED65");

            entity.ToTable("Faculty");

            entity.Property(e => e.FacultyId).HasColumnName("faculty_id");
            entity.Property(e => e.Description)
                .HasMaxLength(500)
                .IsUnicode(false)
                .HasColumnName("description");
            entity.Property(e => e.Name)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("name");
        });

        modelBuilder.Entity<Field>(entity =>
        {
            entity.HasKey(e => e.FieldId).HasName("PK__Field__1BB6F43E2E743F07");

            entity.ToTable("Field");

            entity.Property(e => e.FieldId).HasColumnName("field_id");
            entity.Property(e => e.Description)
                .HasMaxLength(500)
                .IsUnicode(false)
                .HasColumnName("description");
            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .IsUnicode(false)
                .HasColumnName("name");
        });

        modelBuilder.Entity<FundingOpportunity>(entity =>
        {
            entity.HasKey(e => e.FundId).HasName("PK__Funding___B3D22395DEFF9BC0");

            entity.ToTable("Funding_Opportunity");

            entity.Property(e => e.FundId).HasColumnName("fund_id");
            entity.Property(e => e.Agency)
                .HasMaxLength(255)
                .IsUnicode(false)
                .HasColumnName("agency");
            entity.Property(e => e.Amount)
                .HasColumnType("decimal(10, 2)")
                .HasColumnName("amount");
            entity.Property(e => e.Deadline)
                .HasColumnType("datetime")
                .HasColumnName("deadline");
            entity.Property(e => e.EligibilityConditions)
                .HasMaxLength(255)
                .IsUnicode(false)
                .HasColumnName("eligibility_conditions");
            entity.Property(e => e.Name)
                .HasMaxLength(255)
                .IsUnicode(false)
                .HasColumnName("name");
            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasDefaultValue("Open")
                .HasColumnName("status");
            entity.Property(e => e.Type)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("type");

            entity.HasMany(d => d.Parts).WithMany(p => p.Funds)
                .UsingEntity<Dictionary<string, object>>(
                    "FundSupportsMobility",
                    r => r.HasOne<Mobility>().WithMany()
                        .HasForeignKey("PartId")
                        .HasConstraintName("FK__Fund_Supp__part___14E61A24"),
                    l => l.HasOne<FundingOpportunity>().WithMany()
                        .HasForeignKey("FundId")
                        .HasConstraintName("FK__Fund_Supp__fund___13F1F5EB"),
                    j =>
                    {
                        j.HasKey("FundId", "PartId").HasName("PK__Fund_Sup__29DC1C3E3353B783");
                        j.ToTable("Fund_Supports_Mobility");
                        j.IndexerProperty<int>("FundId").HasColumnName("fund_id");
                        j.IndexerProperty<int>("PartId").HasColumnName("part_id");
                    });
        });

        modelBuilder.Entity<GeneralMoU>(entity =>
        {
            entity.HasKey(e => e.AgreementId).HasName("PK__General___A476FBDFD6D6DC79");

            entity.ToTable("General_MoU");

            entity.Property(e => e.AgreementId)
                .ValueGeneratedNever()
                .HasColumnName("agreement_id");
            entity.Property(e => e.CollabScope)
                .HasMaxLength(500)
                .IsUnicode(false)
                .HasColumnName("collab_scope");
            entity.Property(e => e.Intent)
                .HasMaxLength(500)
                .IsUnicode(false)
                .HasColumnName("intent");
            entity.Property(e => e.RenewalTerms)
                .HasMaxLength(300)
                .IsUnicode(false)
                .HasColumnName("renewal_terms");

            entity.HasOne(d => d.Agreement).WithOne(p => p.GeneralMoU)
                .HasForeignKey<GeneralMoU>(d => d.AgreementId)
                .HasConstraintName("FK__General_M__agree__2B0A656D");
        });

        modelBuilder.Entity<Giu>(entity =>
        {
            entity.HasKey(e => e.UniId).HasName("PK__GIU__5D928CDEE2C38112");

            entity.ToTable("GIU");

            entity.Property(e => e.UniId)
                .ValueGeneratedNever()
                .HasColumnName("uni_id");

            entity.HasOne(d => d.Uni).WithOne(p => p.Giu)
                .HasForeignKey<Giu>(d => d.UniId)
                .HasConstraintName("FK__GIU__uni_id__3B75D760");
        });

        modelBuilder.Entity<GiuAcademic>(entity =>
        {
            entity.HasKey(e => e.PersonId).HasName("PK__GIU_Acad__543848DF400980D0");

            entity.ToTable("GIU_Academic");

            entity.Property(e => e.PersonId)
                .ValueGeneratedNever()
                .HasColumnName("person_id");
            entity.Property(e => e.AcademicRank)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("academic_rank");
            entity.Property(e => e.DeptId).HasColumnName("dept_id");

            entity.HasOne(d => d.Dept).WithMany(p => p.GiuAcademics)
                .HasForeignKey(d => d.DeptId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__GIU_Acade__dept___571DF1D5");

            entity.HasOne(d => d.Person).WithOne(p => p.GiuAcademic)
                .HasForeignKey<GiuAcademic>(d => d.PersonId)
                .HasConstraintName("FK__GIU_Acade__perso__5629CD9C");

            entity.HasMany(d => d.Areas).WithMany(p => p.Academics)
                .UsingEntity<Dictionary<string, object>>(
                    "GiuInterest",
                    r => r.HasOne<ResearchArea>().WithMany()
                        .HasForeignKey("AreaId")
                        .HasConstraintName("FK__GIU_Inter__area___18B6AB08"),
                    l => l.HasOne<GiuAcademic>().WithMany()
                        .HasForeignKey("AcademicId")
                        .HasConstraintName("FK__GIU_Inter__acade__17C286CF"),
                    j =>
                    {
                        j.HasKey("AcademicId", "AreaId").HasName("PK__GIU_Inte__67FC1FA2776AF9D6");
                        j.ToTable("GIU_Interest");
                        j.IndexerProperty<int>("AcademicId").HasColumnName("academic_id");
                        j.IndexerProperty<int>("AreaId").HasColumnName("area_id");
                    });
        });

        modelBuilder.Entity<GiuParticipate>(entity =>
        {
            entity.HasKey(e => new { e.AcademicId, e.ProjectId }).HasName("PK__GIU_Part__25BE5095015EFAC7");

            entity.ToTable("GIU_Participates");

            entity.Property(e => e.AcademicId).HasColumnName("academic_id");
            entity.Property(e => e.ProjectId).HasColumnName("project_id");
            entity.Property(e => e.Role)
                .HasMaxLength(255)
                .IsUnicode(false)
                .HasColumnName("role");

            entity.HasOne(d => d.Academic).WithMany(p => p.GiuParticipates)
                .HasForeignKey(d => d.AcademicId)
                .HasConstraintName("FK__GIU_Parti__acade__0880433F");

            entity.HasOne(d => d.Project).WithMany(p => p.GiuParticipates)
                .HasForeignKey(d => d.ProjectId)
                .HasConstraintName("FK__GIU_Parti__proje__09746778");
        });

        modelBuilder.Entity<Interview>(entity =>
        {
            entity.HasKey(e => e.InterviewId).HasName("PK__Intervie__141E55524D700F8A");

            entity.ToTable("Interview");

            entity.Property(e => e.InterviewId).HasColumnName("interview_id");
            entity.Property(e => e.AppId).HasColumnName("app_id");
            entity.Property(e => e.Date).HasColumnName("date");
            entity.Property(e => e.LocationMode)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("location_mode");
            entity.Property(e => e.Notes)
                .HasMaxLength(500)
                .IsUnicode(false)
                .HasColumnName("notes");
            entity.Property(e => e.Outcome)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("outcome");
            entity.Property(e => e.Time).HasColumnName("time");

            entity.HasOne(d => d.App).WithMany(p => p.Interviews)
                .HasForeignKey(d => d.AppId)
                .HasConstraintName("FK__Interview__app_i__339FAB6E");
        });

        modelBuilder.Entity<Interviewer>(entity =>
        {
            entity.HasKey(e => e.InterviewerId).HasName("PK__Intervie__7D1E9EDFB9B4D88C");

            entity.ToTable("Interviewer");

            entity.HasIndex(e => e.PersonId, "UQ__Intervie__543848DE1FD279FF").IsUnique();

            entity.Property(e => e.InterviewerId).HasColumnName("interviewer_id");
            entity.Property(e => e.PersonId).HasColumnName("person_id");
            entity.Property(e => e.Role)
                .HasMaxLength(100)
                .IsUnicode(false)
                .HasColumnName("role");

            entity.HasOne(d => d.Person).WithOne(p => p.Interviewer)
                .HasForeignKey<Interviewer>(d => d.PersonId)
                .HasConstraintName("FK__Interview__perso__619B8048");

            entity.HasMany(d => d.Interviews).WithMany(p => p.Interviewers)
                .UsingEntity<Dictionary<string, object>>(
                    "ConductsInterview",
                    r => r.HasOne<Interview>().WithMany()
                        .HasForeignKey("InterviewId")
                        .HasConstraintName("FK__Conducts___inter__00DF2177"),
                    l => l.HasOne<Interviewer>().WithMany()
                        .HasForeignKey("InterviewerId")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK__Conducts___inter__01D345B0"),
                    j =>
                    {
                        j.HasKey("InterviewerId", "InterviewId").HasName("PK__Conducts__4C5F7B8A15C17D65");
                        j.ToTable("Conducts_Interview");
                        j.IndexerProperty<int>("InterviewerId").HasColumnName("interviewer_id");
                        j.IndexerProperty<int>("InterviewId").HasColumnName("interview_id");
                    });
        });

        modelBuilder.Entity<MobAgrSemester>(entity =>
        {
            entity.HasKey(e => new { e.AgreementId, e.Semester }).HasName("PK__Mob_Agr___846EB070AB76A2E9");

            entity.ToTable("Mob_Agr_Semester");

            entity.Property(e => e.AgreementId).HasColumnName("agreement_id");
            entity.Property(e => e.Semester)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("semester");

            entity.HasOne(d => d.Agreement).WithMany(p => p.MobAgrSemesters)
                .HasForeignKey(d => d.AgreementId)
                .HasConstraintName("FK__Mob_Agr_S__agree__25518C17");
        });

        modelBuilder.Entity<Mobility>(entity =>
        {
            entity.HasKey(e => e.PartId).HasName("PK__Mobility__A0E3FAB850BE1D9D");

            entity.ToTable("Mobility");

            entity.Property(e => e.PartId)
                .ValueGeneratedNever()
                .HasColumnName("part_id");
            entity.Property(e => e.DuringStatus)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("during_status");
            entity.Property(e => e.FinalOutcome)
                .HasMaxLength(300)
                .IsUnicode(false)
                .HasColumnName("final_outcome");
            entity.Property(e => e.HostUniId).HasColumnName("host_uni_id");
            entity.Property(e => e.PostStatus)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("post_status");
            entity.Property(e => e.PreTravelStatus)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("pre_travel_status");

            entity.HasOne(d => d.HostUni).WithMany(p => p.Mobilities)
                .HasForeignKey(d => d.HostUniId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Mobility__host_u__3E1D39E1");

            entity.HasOne(d => d.Part).WithOne(p => p.Mobility)
                .HasForeignKey<Mobility>(d => d.PartId)
                .HasConstraintName("FK__Mobility__part_i__3D2915A8");
        });

        modelBuilder.Entity<MobilityAgreement>(entity =>
        {
            entity.HasKey(e => e.AgreementId).HasName("PK__Mobility__A476FBDF4EDCA7C4");

            entity.ToTable("Mobility_Agreement");

            entity.Property(e => e.AgreementId)
                .ValueGeneratedNever()
                .HasColumnName("agreement_id");
            entity.Property(e => e.DoubleDegreeTerms)
                .HasMaxLength(500)
                .IsUnicode(false)
                .HasColumnName("double_degree_terms");
            entity.Property(e => e.ExchangeTerms)
                .HasMaxLength(500)
                .IsUnicode(false)
                .HasColumnName("exchange_terms");
            entity.Property(e => e.SeatQuota).HasColumnName("seat_quota");
            entity.Property(e => e.TuitionArrangement)
                .HasMaxLength(300)
                .IsUnicode(false)
                .HasColumnName("tuition_arrangement");

            entity.HasOne(d => d.Agreement).WithOne(p => p.MobilityAgreement)
                .HasForeignKey<MobilityAgreement>(d => d.AgreementId)
                .HasConstraintName("FK__Mobility___agree__2180FB33");

            entity.HasMany(d => d.Programs).WithMany(p => p.Agreements)
                .UsingEntity<Dictionary<string, object>>(
                    "MobAgrProgram",
                    r => r.HasOne<Program>().WithMany()
                        .HasForeignKey("ProgramId")
                        .HasConstraintName("FK__Mob_Agr_P__progr__24285DB4"),
                    l => l.HasOne<MobilityAgreement>().WithMany()
                        .HasForeignKey("AgreementId")
                        .HasConstraintName("FK__Mob_Agr_P__agree__2334397B"),
                    j =>
                    {
                        j.HasKey("AgreementId", "ProgramId").HasName("PK__Mob_Agr___77D172D55A2034BA");
                        j.ToTable("Mob_Agr_Program");
                        j.IndexerProperty<int>("AgreementId").HasColumnName("agreement_id");
                        j.IndexerProperty<int>("ProgramId").HasColumnName("program_id");
                    });
        });

        modelBuilder.Entity<MobilityProgram>(entity =>
        {
            entity.HasKey(e => e.OppId).HasName("PK__Mobility__29E3E8BCD36CDB8E");

            entity.ToTable("Mobility_Program");

            entity.Property(e => e.OppId)
                .ValueGeneratedNever()
                .HasColumnName("opp_id");
            entity.Property(e => e.Duration)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("duration");
            entity.Property(e => e.HostUniId).HasColumnName("host_uni_id");
            entity.Property(e => e.MobilityType)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("mobility_type");
            entity.Property(e => e.SendingUniId).HasColumnName("sending_uni_id");

            entity.HasOne(d => d.HostUni).WithMany(p => p.MobilityProgramHostUnis)
                .HasForeignKey(d => d.HostUniId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Mobility___host___114A936A");

            entity.HasOne(d => d.Opp).WithOne(p => p.MobilityProgram)
                .HasForeignKey<MobilityProgram>(d => d.OppId)
                .HasConstraintName("FK__Mobility___opp_i__0F624AF8");

            entity.HasOne(d => d.SendingUni).WithMany(p => p.MobilityProgramSendingUnis)
                .HasForeignKey(d => d.SendingUniId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Mobility___sendi__10566F31");
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(e => e.NotifId).HasName("PK__Notifica__CDF18E6C4E0439CF");

            entity.ToTable("Notification");

            entity.Property(e => e.NotifId).HasColumnName("notif_id");
            entity.Property(e => e.Category)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("category");
            entity.Property(e => e.Message)
                .HasMaxLength(500)
                .IsUnicode(false)
                .HasColumnName("message");
            entity.Property(e => e.ReadStatus).HasColumnName("read_status");
            entity.Property(e => e.RecipientId).HasColumnName("recipient_id");
            entity.Property(e => e.Timestamp)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("timestamp");
            entity.Property(e => e.Urgency)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasDefaultValue("Low")
                .HasColumnName("urgency");

            entity.HasOne(d => d.Recipient).WithMany(p => p.Notifications)
                .HasForeignKey(d => d.RecipientId)
                .HasConstraintName("FK__Notificat__recip__6C190EBB");
        });

        modelBuilder.Entity<OppLanguageReq>(entity =>
        {
            entity.HasKey(e => new { e.OppId, e.LanguageReq }).HasName("PK__Opp_Lang__D91DBDF718CA9373");

            entity.ToTable("Opp_Language_Req");

            entity.Property(e => e.OppId).HasColumnName("opp_id");
            entity.Property(e => e.LanguageReq)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("language_req");

            entity.HasOne(d => d.Opp).WithMany(p => p.OppLanguageReqs)
                .HasForeignKey(d => d.OppId)
                .HasConstraintName("FK__Opp_Langu__opp_i__7F2BE32F");
        });

        modelBuilder.Entity<OppRelevantDate>(entity =>
        {
            entity.HasKey(e => new { e.OppId, e.RelevantDate }).HasName("PK__Opp_Rele__041392FFEE39D55B");

            entity.ToTable("Opp_Relevant_Date");

            entity.Property(e => e.OppId).HasColumnName("opp_id");
            entity.Property(e => e.RelevantDate).HasColumnName("relevant_date");

            entity.HasOne(d => d.Opp).WithMany(p => p.OppRelevantDates)
                .HasForeignKey(d => d.OppId)
                .HasConstraintName("FK__Opp_Relev__opp_i__02084FDA");
        });

        modelBuilder.Entity<Opportunity>(entity =>
        {
            entity.HasKey(e => e.OppId).HasName("PK__Opportun__29E3E8BCBC64FF64");

            entity.ToTable("Opportunity");

            entity.Property(e => e.OppId).HasColumnName("opp_id");
            entity.Property(e => e.AgreementId).HasColumnName("agreement_id");
            entity.Property(e => e.AppCloseDate).HasColumnName("app_close_date");
            entity.Property(e => e.AppOpenDate).HasColumnName("app_open_date");
            entity.Property(e => e.Capacity).HasColumnName("capacity");
            entity.Property(e => e.Description)
                .HasMaxLength(1000)
                .IsUnicode(false)
                .HasColumnName("description");
            entity.Property(e => e.LocationMode)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("location_mode");
            entity.Property(e => e.OfferedByRepId).HasColumnName("offered_by_rep_id");
            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasDefaultValue("Open")
                .HasColumnName("status");
            entity.Property(e => e.Title)
                .HasMaxLength(200)
                .IsUnicode(false)
                .HasColumnName("title");
            entity.Property(e => e.Type)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("type");

            entity.HasOne(d => d.Agreement).WithMany(p => p.Opportunities)
                .HasForeignKey(d => d.AgreementId)
                .HasConstraintName("FK__Opportuni__agree__7B5B524B");

            entity.HasOne(d => d.OfferedByRep).WithMany(p => p.Opportunities)
                .HasForeignKey(d => d.OfferedByRepId)
                .HasConstraintName("FK__Opportuni__offer__7C4F7684");

            entity.HasMany(d => d.Courses).WithMany(p => p.Opps)
                .UsingEntity<Dictionary<string, object>>(
                    "OppPrereqCourse",
                    r => r.HasOne<Course>().WithMany()
                        .HasForeignKey("CourseId")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK__Opp_Prere__cours__72910220"),
                    l => l.HasOne<Opportunity>().WithMany()
                        .HasForeignKey("OppId")
                        .HasConstraintName("FK__Opp_Prere__opp_i__719CDDE7"),
                    j =>
                    {
                        j.HasKey("OppId", "CourseId").HasName("PK__Opp_Prer__D11207C6AE1A5A62");
                        j.ToTable("Opp_Prereq_Course");
                        j.IndexerProperty<int>("OppId").HasColumnName("opp_id");
                        j.IndexerProperty<int>("CourseId").HasColumnName("course_id");
                    });

            entity.HasMany(d => d.Fields).WithMany(p => p.Opps)
                .UsingEntity<Dictionary<string, object>>(
                    "OppField",
                    r => r.HasOne<Field>().WithMany()
                        .HasForeignKey("FieldId")
                        .HasConstraintName("FK__Opp_Field__field__6AEFE058"),
                    l => l.HasOne<Opportunity>().WithMany()
                        .HasForeignKey("OppId")
                        .HasConstraintName("FK__Opp_Field__opp_i__69FBBC1F"),
                    j =>
                    {
                        j.HasKey("OppId", "FieldId").HasName("PK__Opp_Fiel__D85887FF9E06B5DB");
                        j.ToTable("Opp_Field");
                        j.IndexerProperty<int>("OppId").HasColumnName("opp_id");
                        j.IndexerProperty<int>("FieldId").HasColumnName("field_id");
                    });

            entity.HasMany(d => d.Programs).WithMany(p => p.Opps)
                .UsingEntity<Dictionary<string, object>>(
                    "OppEligibleProgram",
                    r => r.HasOne<Program>().WithMany()
                        .HasForeignKey("ProgramId")
                        .HasConstraintName("FK__Opp_Eligi__progr__6EC0713C"),
                    l => l.HasOne<Opportunity>().WithMany()
                        .HasForeignKey("OppId")
                        .HasConstraintName("FK__Opp_Eligi__opp_i__6DCC4D03"),
                    j =>
                    {
                        j.HasKey("OppId", "ProgramId").HasName("PK__Opp_Elig__FA4461B6D0714FED");
                        j.ToTable("Opp_Eligible_Program");
                        j.IndexerProperty<int>("OppId").HasColumnName("opp_id");
                        j.IndexerProperty<int>("ProgramId").HasColumnName("program_id");
                    });

            entity.HasMany(d => d.Skills).WithMany(p => p.Opps)
                .UsingEntity<Dictionary<string, object>>(
                    "OppSkill",
                    r => r.HasOne<Skill>().WithMany()
                        .HasForeignKey("SkillId")
                        .HasConstraintName("FK__Opp_Skill__skill__76619304"),
                    l => l.HasOne<Opportunity>().WithMany()
                        .HasForeignKey("OppId")
                        .HasConstraintName("FK__Opp_Skill__opp_i__756D6ECB"),
                    j =>
                    {
                        j.HasKey("OppId", "SkillId").HasName("PK__Opp_Skil__A658408BF2CBD4EC");
                        j.ToTable("Opp_Skill");
                        j.IndexerProperty<int>("OppId").HasColumnName("opp_id");
                        j.IndexerProperty<int>("SkillId").HasColumnName("skill_id");
                    });
        });

        modelBuilder.Entity<Participation>(entity =>
        {
            entity.HasKey(e => e.PartId).HasName("PK__Particip__A0E3FAB83F7DFB3B");

            entity.ToTable("Participation");

            entity.HasIndex(e => e.AppId, "UQ__Particip__6F8A0A35E8AD5ACA").IsUnique();

            entity.Property(e => e.PartId).HasColumnName("part_id");
            entity.Property(e => e.AppId).HasColumnName("app_id");
            entity.Property(e => e.EndDate).HasColumnName("end_date");
            entity.Property(e => e.StartDate).HasColumnName("start_date");
            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasDefaultValue("Active")
                .HasColumnName("status");

            entity.HasOne(d => d.App).WithOne(p => p.Participation)
                .HasForeignKey<Participation>(d => d.AppId)
                .HasConstraintName("FK__Participa__app_i__3A4CA8FD");
        });

        modelBuilder.Entity<PartnerDepartment>(entity =>
        {
            entity.HasKey(e => e.PdeptId).HasName("PK__Partner___89D869970A30A9BD");

            entity.ToTable("Partner_Department");

            entity.Property(e => e.PdeptId).HasColumnName("pdept_id");
            entity.Property(e => e.Description)
                .HasMaxLength(500)
                .IsUnicode(false)
                .HasColumnName("description");
            entity.Property(e => e.Name)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("name");
            entity.Property(e => e.PartnerUniId).HasColumnName("partner_uni_id");

            entity.HasOne(d => d.PartnerUni).WithMany(p => p.PartnerDepartments)
                .HasForeignKey(d => d.PartnerUniId)
                .HasConstraintName("FK__Partner_D__partn__412EB0B6");
        });

        modelBuilder.Entity<PartnerProfessor>(entity =>
        {
            entity.HasKey(e => e.PersonId).HasName("PK__Partner___543848DF32535F59");

            entity.ToTable("Partner_Professor");

            entity.Property(e => e.PersonId)
                .ValueGeneratedNever()
                .HasColumnName("person_id");
            entity.Property(e => e.PdeptId).HasColumnName("pdept_id");
            entity.Property(e => e.Title)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("title");

            entity.HasOne(d => d.Pdept).WithMany(p => p.PartnerProfessors)
                .HasForeignKey(d => d.PdeptId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Partner_P__pdept__5AEE82B9");

            entity.HasOne(d => d.Person).WithOne(p => p.PartnerProfessor)
                .HasForeignKey<PartnerProfessor>(d => d.PersonId)
                .HasConstraintName("FK__Partner_P__perso__59FA5E80");

            entity.HasMany(d => d.Areas).WithMany(p => p.PartnerProfs)
                .UsingEntity<Dictionary<string, object>>(
                    "PpInterest",
                    r => r.HasOne<ResearchArea>().WithMany()
                        .HasForeignKey("AreaId")
                        .HasConstraintName("FK__PP_Intere__area___1C873BEC"),
                    l => l.HasOne<PartnerProfessor>().WithMany()
                        .HasForeignKey("PartnerProfId")
                        .HasConstraintName("FK__PP_Intere__partn__1B9317B3"),
                    j =>
                    {
                        j.HasKey("PartnerProfId", "AreaId").HasName("PK__PP_Inter__004A95190FA498C3");
                        j.ToTable("PP_Interest");
                        j.IndexerProperty<int>("PartnerProfId").HasColumnName("partner_prof_id");
                        j.IndexerProperty<int>("AreaId").HasColumnName("area_id");
                    });
        });

        modelBuilder.Entity<PartnerProgram>(entity =>
        {
            entity.HasKey(e => e.PprogId).HasName("PK__Partner___B37BEC58A220FB79");

            entity.ToTable("Partner_Program");

            entity.Property(e => e.PprogId).HasColumnName("pprog_id");
            entity.Property(e => e.DegreeLevel)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("degree_level");
            entity.Property(e => e.Description)
                .HasMaxLength(500)
                .IsUnicode(false)
                .HasColumnName("description");
            entity.Property(e => e.Name)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("name");
            entity.Property(e => e.PdeptId).HasColumnName("pdept_id");

            entity.HasOne(d => d.Pdept).WithMany(p => p.PartnerPrograms)
                .HasForeignKey(d => d.PdeptId)
                .HasConstraintName("FK__Partner_P__pdept__440B1D61");

            entity.HasMany(d => d.Fields).WithMany(p => p.Pprogs)
                .UsingEntity<Dictionary<string, object>>(
                    "PartnerProgramField",
                    r => r.HasOne<Field>().WithMany()
                        .HasForeignKey("FieldId")
                        .HasConstraintName("FK__Partner_P__field__2057CCD0"),
                    l => l.HasOne<PartnerProgram>().WithMany()
                        .HasForeignKey("PprogId")
                        .HasConstraintName("FK__Partner_P__pprog__1F63A897"),
                    j =>
                    {
                        j.HasKey("PprogId", "FieldId").HasName("PK__Partner___42C0831B1B1D9844");
                        j.ToTable("Partner_Program_Field");
                        j.IndexerProperty<int>("PprogId").HasColumnName("pprog_id");
                        j.IndexerProperty<int>("FieldId").HasColumnName("field_id");
                    });
        });

        modelBuilder.Entity<PartnerUniversity>(entity =>
        {
            entity.HasKey(e => e.UniId).HasName("PK__Partner___5D928CDEE6A17430");

            entity.ToTable("Partner_University");

            entity.Property(e => e.UniId)
                .ValueGeneratedNever()
                .HasColumnName("uni_id");
            entity.Property(e => e.ContactInfo)
                .HasMaxLength(300)
                .IsUnicode(false)
                .HasColumnName("contact_info");
            entity.Property(e => e.PartnershipStatus)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("partnership_status");

            entity.HasOne(d => d.Uni).WithOne(p => p.PartnerUniversity)
                .HasForeignKey<PartnerUniversity>(d => d.UniId)
                .HasConstraintName("FK__Partner_U__uni_i__3E52440B");
        });

        modelBuilder.Entity<Person>(entity =>
        {
            entity.HasKey(e => e.PersonId).HasName("PK__Person__543848DF32595CA2");

            entity.ToTable("Person");

            entity.HasIndex(e => e.Email, "UQ__Person__AB6E61648D070853").IsUnique();

            entity.HasIndex(e => e.Phone, "UQ__Person__B43B145F0E8B1BA5").IsUnique();

            entity.Property(e => e.PersonId).HasColumnName("person_id");
            entity.Property(e => e.AccountStatus)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasDefaultValue("Active")
                .HasColumnName("account_status");
            entity.Property(e => e.Email)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("email");
            entity.Property(e => e.FullName)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("full_name");
            entity.Property(e => e.Password)
                .HasMaxLength(255)
                .IsUnicode(false)
                .HasDefaultValue("123456")
                .HasColumnName("password");
            entity.Property(e => e.Phone)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("phone");
            entity.Property(e => e.ProfilePicture)
                .HasMaxLength(300)
                .IsUnicode(false)
                .HasColumnName("profile_picture");
        });

        modelBuilder.Entity<PpParticipate>(entity =>
        {
            entity.HasKey(e => new { e.PartnerProfId, e.ProjectId }).HasName("PK__PP_Parti__4208DA2E6B4D3ECE");

            entity.ToTable("PP_Participates");

            entity.Property(e => e.PartnerProfId).HasColumnName("partner_prof_id");
            entity.Property(e => e.ProjectId).HasColumnName("project_id");
            entity.Property(e => e.Role)
                .HasMaxLength(255)
                .IsUnicode(false)
                .HasColumnName("role");

            entity.HasOne(d => d.PartnerProf).WithMany(p => p.PpParticipates)
                .HasForeignKey(d => d.PartnerProfId)
                .HasConstraintName("FK__PP_Partic__partn__0C50D423");

            entity.HasOne(d => d.Project).WithMany(p => p.PpParticipates)
                .HasForeignKey(d => d.ProjectId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__PP_Partic__proje__0D44F85C");
        });

        modelBuilder.Entity<ProfessorVisit>(entity =>
        {
            entity.HasKey(e => e.VisitId).HasName("PK__Professo__375A75E192EB487F");

            entity.ToTable("Professor_Visit");

            entity.Property(e => e.VisitId).HasColumnName("visit_id");
            entity.Property(e => e.AccommodationArr)
                .HasMaxLength(300)
                .IsUnicode(false)
                .HasColumnName("accommodation_arr");
            entity.Property(e => e.AgreementId).HasColumnName("agreement_id");
            entity.Property(e => e.CoordinatorId).HasColumnName("coordinator_id");
            entity.Property(e => e.EndDate).HasColumnName("end_date");
            entity.Property(e => e.FollowUpReport)
                .HasMaxLength(1000)
                .IsUnicode(false)
                .HasColumnName("follow_up_report");
            entity.Property(e => e.HostFacultyId).HasColumnName("host_faculty_id");
            entity.Property(e => e.PartnerProfId).HasColumnName("partner_prof_id");
            entity.Property(e => e.Purpose)
                .HasMaxLength(300)
                .IsUnicode(false)
                .HasColumnName("purpose");
            entity.Property(e => e.StartDate).HasColumnName("start_date");
            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasDefaultValue("Requested")
                .HasColumnName("status");
            entity.Property(e => e.TravelArr)
                .HasMaxLength(300)
                .IsUnicode(false)
                .HasColumnName("travel_arr");

            entity.HasOne(d => d.Agreement).WithMany(p => p.ProfessorVisits)
                .HasForeignKey(d => d.AgreementId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Professor__agree__5224328E");

            entity.HasOne(d => d.Coordinator).WithMany(p => p.ProfessorVisits)
                .HasForeignKey(d => d.CoordinatorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Professor__coord__51300E55");

            entity.HasOne(d => d.HostFaculty).WithMany(p => p.ProfessorVisits)
                .HasForeignKey(d => d.HostFacultyId)
                .HasConstraintName("FK__Professor__host___503BEA1C");

            entity.HasOne(d => d.PartnerProf).WithMany(p => p.ProfessorVisits)
                .HasForeignKey(d => d.PartnerProfId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Professor__partn__4F47C5E3");
        });

        modelBuilder.Entity<Program>(entity =>
        {
            entity.HasKey(e => e.ProgramId).HasName("PK__Program__3A7890AC5208271E");

            entity.ToTable("Program");

            entity.Property(e => e.ProgramId).HasColumnName("program_id");
            entity.Property(e => e.DegreeLevel)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("degree_level");
            entity.Property(e => e.DeptId).HasColumnName("dept_id");
            entity.Property(e => e.Description)
                .HasMaxLength(500)
                .IsUnicode(false)
                .HasColumnName("description");
            entity.Property(e => e.Name)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("name");
            entity.Property(e => e.TotalCreditHours).HasColumnName("total_credit_hours");

            entity.HasOne(d => d.Dept).WithMany(p => p.Programs)
                .HasForeignKey(d => d.DeptId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Program__dept_id__2A4B4B5E");

            entity.HasMany(d => d.Fields).WithMany(p => p.Programs)
                .UsingEntity<Dictionary<string, object>>(
                    "ProgramField",
                    r => r.HasOne<Field>().WithMany()
                        .HasForeignKey("FieldId")
                        .HasConstraintName("FK__Program_F__field__2CBDA3B5"),
                    l => l.HasOne<Program>().WithMany()
                        .HasForeignKey("ProgramId")
                        .HasConstraintName("FK__Program_F__progr__2BC97F7C"),
                    j =>
                    {
                        j.HasKey("ProgramId", "FieldId").HasName("PK__Program___CBC3FFEF2FE996E4");
                        j.ToTable("Program_Field");
                        j.IndexerProperty<int>("ProgramId").HasColumnName("program_id");
                        j.IndexerProperty<int>("FieldId").HasColumnName("field_id");
                    });
        });

        modelBuilder.Entity<ProgramParticipation>(entity =>
        {
            entity.HasKey(e => e.PartId).HasName("PK__Program___A0E3FAB83A1D23D2");

            entity.ToTable("Program_Participation");

            entity.Property(e => e.PartId)
                .ValueGeneratedNever()
                .HasColumnName("part_id");
            entity.Property(e => e.PaymentStatus)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("payment_status");
            entity.Property(e => e.TravelStatus)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("travel_status");
            entity.Property(e => e.VisaStatus)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("visa_status");

            entity.HasOne(d => d.Part).WithOne(p => p.ProgramParticipation)
                .HasForeignKey<ProgramParticipation>(d => d.PartId)
                .HasConstraintName("FK__Program_P__part___40F9A68C");
        });

        modelBuilder.Entity<ProjectDeadline>(entity =>
        {
            entity.HasKey(e => new { e.ProjectId, e.Deadline }).HasName("PK__Project___6E06E22EF1BF0585");

            entity.ToTable("Project_Deadline");

            entity.Property(e => e.ProjectId).HasColumnName("project_id");
            entity.Property(e => e.Deadline).HasColumnName("deadline");

            entity.HasOne(d => d.Project).WithMany(p => p.ProjectDeadlines)
                .HasForeignKey(d => d.ProjectId)
                .HasConstraintName("FK__Project_D__proje__671F4F74");
        });

        modelBuilder.Entity<ResearchAgreement>(entity =>
        {
            entity.HasKey(e => e.AgreementId).HasName("PK__Research__A476FBDF88C9ACB5");

            entity.ToTable("Research_Agreement");

            entity.Property(e => e.AgreementId)
                .ValueGeneratedNever()
                .HasColumnName("agreement_id");
            entity.Property(e => e.FundingFramework)
                .HasMaxLength(300)
                .IsUnicode(false)
                .HasColumnName("funding_framework");
            entity.Property(e => e.IpTerms)
                .HasMaxLength(500)
                .IsUnicode(false)
                .HasColumnName("ip_terms");

            entity.HasOne(d => d.Agreement).WithOne(p => p.ResearchAgreement)
                .HasForeignKey<ResearchAgreement>(d => d.AgreementId)
                .HasConstraintName("FK__Research___agree__282DF8C2");

            entity.HasMany(d => d.Areas).WithMany(p => p.Agreements)
                .UsingEntity<Dictionary<string, object>>(
                    "ResAgrArea",
                    r => r.HasOne<ResearchArea>().WithMany()
                        .HasForeignKey("AreaId")
                        .HasConstraintName("FK__Res_Agr_A__area___7A3223E8"),
                    l => l.HasOne<ResearchAgreement>().WithMany()
                        .HasForeignKey("AgreementId")
                        .HasConstraintName("FK__Res_Agr_A__agree__793DFFAF"),
                    j =>
                    {
                        j.HasKey("AgreementId", "AreaId").HasName("PK__Res_Agr___0DF32D09364E6FC5");
                        j.ToTable("Res_Agr_Area");
                        j.IndexerProperty<int>("AgreementId").HasColumnName("agreement_id");
                        j.IndexerProperty<int>("AreaId").HasColumnName("area_id");
                    });
        });

        modelBuilder.Entity<ResearchArea>(entity =>
        {
            entity.HasKey(e => e.AreaId).HasName("PK__Research__985D6D6BA173523E");

            entity.ToTable("Research_Area");

            entity.Property(e => e.AreaId).HasColumnName("area_id");
            entity.Property(e => e.Description)
                .HasMaxLength(500)
                .IsUnicode(false)
                .HasColumnName("description");
            entity.Property(e => e.FieldId).HasColumnName("field_id");
            entity.Property(e => e.Name)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("name");

            entity.HasOne(d => d.Field).WithMany(p => p.ResearchAreas)
                .HasForeignKey(d => d.FieldId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Research___field__34C8D9D1");
        });

        modelBuilder.Entity<ResearchOutput>(entity =>
        {
            entity.HasKey(e => e.OutputId).HasName("PK__Research__806F743B63D63665");

            entity.ToTable("Research_Output");

            entity.Property(e => e.OutputId).HasColumnName("output_id");
            entity.Property(e => e.Date).HasColumnName("date");
            entity.Property(e => e.ProjectId).HasColumnName("project_id");
            entity.Property(e => e.Reference)
                .HasMaxLength(200)
                .IsUnicode(false)
                .HasColumnName("reference");
            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasDefaultValue("Pending")
                .HasColumnName("status");
            entity.Property(e => e.Title)
                .HasMaxLength(200)
                .IsUnicode(false)
                .HasColumnName("title");
            entity.Property(e => e.Type)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("type");

            entity.HasOne(d => d.Project).WithMany(p => p.ResearchOutputs)
                .HasForeignKey(d => d.ProjectId)
                .HasConstraintName("FK__Research___proje__6442E2C9");
        });

        modelBuilder.Entity<ResearchProject>(entity =>
        {
            entity.HasKey(e => e.ProjectId).HasName("PK__Research__BC799E1FE1E27573");

            entity.ToTable("Research_Project");

            entity.Property(e => e.ProjectId).HasColumnName("project_id");
            entity.Property(e => e.Description)
                .HasMaxLength(1000)
                .IsUnicode(false)
                .HasColumnName("description");
            entity.Property(e => e.EndDate).HasColumnName("end_date");
            entity.Property(e => e.ResAgreementId).HasColumnName("res_agreement_id");
            entity.Property(e => e.StartDate).HasColumnName("start_date");
            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasDefaultValue("Active")
                .HasColumnName("status");
            entity.Property(e => e.Title)
                .HasMaxLength(200)
                .IsUnicode(false)
                .HasColumnName("title");

            entity.HasOne(d => d.ResAgreement).WithMany(p => p.ResearchProjects)
                .HasForeignKey(d => d.ResAgreementId)
                .HasConstraintName("FK__Research___res_a__5E8A0973");

            entity.HasMany(d => d.Areas).WithMany(p => p.Projects)
                .UsingEntity<Dictionary<string, object>>(
                    "ProjectArea",
                    r => r.HasOne<ResearchArea>().WithMany()
                        .HasForeignKey("AreaId")
                        .HasConstraintName("FK__Project_A__area___05A3D694"),
                    l => l.HasOne<ResearchProject>().WithMany()
                        .HasForeignKey("ProjectId")
                        .HasConstraintName("FK__Project_A__proje__04AFB25B"),
                    j =>
                    {
                        j.HasKey("ProjectId", "AreaId").HasName("PK__Project___15FC48C9AF296620");
                        j.ToTable("Project_Area");
                        j.IndexerProperty<int>("ProjectId").HasColumnName("project_id");
                        j.IndexerProperty<int>("AreaId").HasColumnName("area_id");
                    });

            entity.HasMany(d => d.Funds).WithMany(p => p.Projects)
                .UsingEntity<Dictionary<string, object>>(
                    "ProjectTargetsFund",
                    r => r.HasOne<FundingOpportunity>().WithMany()
                        .HasForeignKey("FundId")
                        .HasConstraintName("FK__Project_T__fund___11158940"),
                    l => l.HasOne<ResearchProject>().WithMany()
                        .HasForeignKey("ProjectId")
                        .HasConstraintName("FK__Project_T__proje__10216507"),
                    j =>
                    {
                        j.HasKey("ProjectId", "FundId").HasName("PK__Project___F744BC264F16CD85");
                        j.ToTable("Project_Targets_Fund");
                        j.IndexerProperty<int>("ProjectId").HasColumnName("project_id");
                        j.IndexerProperty<int>("FundId").HasColumnName("fund_id");
                    });
        });

        modelBuilder.Entity<ShortProgram>(entity =>
        {
            entity.HasKey(e => e.OppId).HasName("PK__Short_Pr__29E3E8BCED109A9E");

            entity.ToTable("Short_Program");

            entity.Property(e => e.OppId)
                .ValueGeneratedNever()
                .HasColumnName("opp_id");
            entity.Property(e => e.Duration)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("duration");
            entity.Property(e => e.HostUniId).HasColumnName("host_uni_id");
            entity.Property(e => e.HostingArrangements)
                .HasMaxLength(300)
                .IsUnicode(false)
                .HasColumnName("hosting_arrangements");
            entity.Property(e => e.Location)
                .HasMaxLength(100)
                .IsUnicode(false)
                .HasColumnName("location");

            entity.HasOne(d => d.HostUni).WithMany(p => p.ShortPrograms)
                .HasForeignKey(d => d.HostUniId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Short_Pro__host___0B91BA14");

            entity.HasOne(d => d.Opp).WithOne(p => p.ShortProgram)
                .HasForeignKey<ShortProgram>(d => d.OppId)
                .HasConstraintName("FK__Short_Pro__opp_i__0A9D95DB");
        });

        modelBuilder.Entity<Skill>(entity =>
        {
            entity.HasKey(e => e.SkillId).HasName("PK__Skill__FBBA8379D7D5EA3B");

            entity.ToTable("Skill");

            entity.Property(e => e.SkillId).HasColumnName("skill_id");
            entity.Property(e => e.Category)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("category");
            entity.Property(e => e.Description)
                .HasMaxLength(500)
                .IsUnicode(false)
                .HasColumnName("description");
            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .IsUnicode(false)
                .HasColumnName("name");
        });

        modelBuilder.Entity<Student>(entity =>
        {
            entity.HasKey(e => e.PersonId).HasName("PK__Student__543848DF0440276E");

            entity.ToTable("Student");

            entity.HasIndex(e => e.StudentNo, "UQ__Student__2A332EC46D286B5A").IsUnique();

            entity.Property(e => e.PersonId)
                .ValueGeneratedNever()
                .HasColumnName("person_id");
            entity.Property(e => e.CurrentSemester).HasColumnName("current_semester");
            entity.Property(e => e.Cv)
                .HasMaxLength(300)
                .IsUnicode(false)
                .HasColumnName("cv");
            entity.Property(e => e.Gpa)
                .HasColumnType("decimal(3, 2)")
                .HasColumnName("gpa");
            entity.Property(e => e.LanguageLevel)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("language_level");
            entity.Property(e => e.ProgramId).HasColumnName("program_id");
            entity.Property(e => e.StudentNo)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasColumnName("student_no");

            entity.HasOne(d => d.Person).WithOne(p => p.Student)
                .HasForeignKey<Student>(d => d.PersonId)
                .HasConstraintName("FK__Student__person___4F7CD00D");

            entity.HasOne(d => d.Program).WithMany(p => p.Students)
                .HasForeignKey(d => d.ProgramId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Student__program__5070F446");

            entity.HasMany(d => d.Courses).WithMany(p => p.Students)
                .UsingEntity<Dictionary<string, object>>(
                    "CompletedCourse",
                    r => r.HasOne<Course>().WithMany()
                        .HasForeignKey("CourseId")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK__Completed__cours__308E3499"),
                    l => l.HasOne<Student>().WithMany()
                        .HasForeignKey("StudentId")
                        .HasConstraintName("FK__Completed__stude__2F9A1060"),
                    j =>
                    {
                        j.HasKey("StudentId", "CourseId").HasName("PK__Complete__D2C2E9E032DD1E07");
                        j.ToTable("Completed_Course");
                        j.IndexerProperty<int>("StudentId").HasColumnName("student_id");
                        j.IndexerProperty<int>("CourseId").HasColumnName("course_id");
                    });

            entity.HasMany(d => d.Skills).WithMany(p => p.Students)
                .UsingEntity<Dictionary<string, object>>(
                    "StudentSkill",
                    r => r.HasOne<Skill>().WithMany()
                        .HasForeignKey("SkillId")
                        .HasConstraintName("FK__Student_S__skill__345EC57D"),
                    l => l.HasOne<Student>().WithMany()
                        .HasForeignKey("StudentId")
                        .HasConstraintName("FK__Student_S__stude__336AA144"),
                    j =>
                    {
                        j.HasKey("StudentId", "SkillId").HasName("PK__Student___A588AEAD9B2D5385");
                        j.ToTable("Student_Skill");
                        j.IndexerProperty<int>("StudentId").HasColumnName("student_id");
                        j.IndexerProperty<int>("SkillId").HasColumnName("skill_id");
                    });
        });

        modelBuilder.Entity<StudentInterest>(entity =>
        {
            entity.HasKey(e => new { e.PersonId, e.Interest }).HasName("PK__Student___78B2F5DA98AF9E24");

            entity.ToTable("Student_Interest");

            entity.Property(e => e.PersonId).HasColumnName("person_id");
            entity.Property(e => e.Interest)
                .HasMaxLength(100)
                .IsUnicode(false)
                .HasColumnName("interest");

            entity.HasOne(d => d.Person).WithMany(p => p.StudentInterests)
                .HasForeignKey(d => d.PersonId)
                .HasConstraintName("FK__Student_I__perso__534D60F1");
        });

        modelBuilder.Entity<ThesisTopic>(entity =>
        {
            entity.HasKey(e => e.OppId).HasName("PK__Thesis_T__29E3E8BC8A887268");

            entity.ToTable("Thesis_Topic");

            entity.Property(e => e.OppId)
                .ValueGeneratedNever()
                .HasColumnName("opp_id");
            entity.Property(e => e.AccommodationInfo)
                .HasMaxLength(300)
                .IsUnicode(false)
                .HasColumnName("accommodation_info");
            entity.Property(e => e.CoSupervisorId).HasColumnName("co_supervisor_id");
            entity.Property(e => e.ExpectedOutcomes)
                .HasMaxLength(500)
                .IsUnicode(false)
                .HasColumnName("expected_outcomes");
            entity.Property(e => e.FundingInfo)
                .HasMaxLength(300)
                .IsUnicode(false)
                .HasColumnName("funding_info");
            entity.Property(e => e.ProviderId).HasColumnName("provider_id");
            entity.Property(e => e.SupervisorId).HasColumnName("supervisor_id");
            entity.Property(e => e.TravelInfo)
                .HasMaxLength(300)
                .IsUnicode(false)
                .HasColumnName("travel_info");

            entity.HasOne(d => d.CoSupervisor).WithMany(p => p.ThesisTopics)
                .HasForeignKey(d => d.CoSupervisorId)
                .HasConstraintName("FK__Thesis_To__co_su__07C12930");

            entity.HasOne(d => d.Opp).WithOne(p => p.ThesisTopic)
                .HasForeignKey<ThesisTopic>(d => d.OppId)
                .HasConstraintName("FK__Thesis_To__opp_i__04E4BC85");

            entity.HasOne(d => d.Provider).WithMany(p => p.ThesisTopics)
                .HasForeignKey(d => d.ProviderId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Thesis_To__provi__05D8E0BE");

            entity.HasOne(d => d.Supervisor).WithMany(p => p.ThesisTopics)
                .HasForeignKey(d => d.SupervisorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Thesis_To__super__06CD04F7");

            entity.HasMany(d => d.Areas).WithMany(p => p.Opps)
                .UsingEntity<Dictionary<string, object>>(
                    "ThesisArea",
                    r => r.HasOne<ResearchArea>().WithMany()
                        .HasForeignKey("AreaId")
                        .HasConstraintName("FK__Thesis_Ar__area___7E02B4CC"),
                    l => l.HasOne<ThesisTopic>().WithMany()
                        .HasForeignKey("OppId")
                        .HasConstraintName("FK__Thesis_Ar__opp_i__7D0E9093"),
                    j =>
                    {
                        j.HasKey("OppId", "AreaId").HasName("PK__Thesis_A__80663E6A6309F6AC");
                        j.ToTable("Thesis_Area");
                        j.IndexerProperty<int>("OppId").HasColumnName("opp_id");
                        j.IndexerProperty<int>("AreaId").HasColumnName("area_id");
                    });
        });

        modelBuilder.Entity<TopicProvider>(entity =>
        {
            entity.HasKey(e => e.PersonId).HasName("PK__Topic_Pr__543848DFE4285F2E");

            entity.ToTable("Topic_Provider");

            entity.Property(e => e.PersonId)
                .ValueGeneratedNever()
                .HasColumnName("person_id");

            entity.HasOne(d => d.Person).WithOne(p => p.TopicProvider)
                .HasForeignKey<TopicProvider>(d => d.PersonId)
                .HasConstraintName("FK__Topic_Pro__perso__6477ECF3");
        });

        modelBuilder.Entity<University>(entity =>
        {
            entity.HasKey(e => e.UniId).HasName("PK__Universi__5D928CDE4B2E33BF");

            entity.ToTable("University");

            entity.Property(e => e.UniId).HasColumnName("uni_id");
            entity.Property(e => e.City)
                .HasMaxLength(60)
                .IsUnicode(false)
                .HasColumnName("city");
            entity.Property(e => e.Country)
                .HasMaxLength(60)
                .IsUnicode(false)
                .HasColumnName("country");
            entity.Property(e => e.Description)
                .HasMaxLength(500)
                .IsUnicode(false)
                .HasColumnName("description");
            entity.Property(e => e.Name)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("name");
        });

        modelBuilder.Entity<VisitOutcome>(entity =>
        {
            entity.HasKey(e => new { e.VisitId, e.Outcome }).HasName("PK__Visit_Ou__FD20F7E9C801E49D");

            entity.ToTable("Visit_Outcome");

            entity.Property(e => e.VisitId).HasColumnName("visit_id");
            entity.Property(e => e.Outcome)
                .HasMaxLength(200)
                .IsUnicode(false)
                .HasColumnName("outcome");

            entity.HasOne(d => d.Visit).WithMany(p => p.VisitOutcomes)
                .HasForeignKey(d => d.VisitId)
                .HasConstraintName("FK__Visit_Out__visit__55009F39");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
