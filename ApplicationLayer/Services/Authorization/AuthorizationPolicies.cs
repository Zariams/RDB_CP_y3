namespace ApplicationLayer.Services.Authorization
{
    public static class AuthorizationPolicies
    {
        public const string TeacherOwnsDiscipline = "TeacherOwnsDiscipline";
        public const string TeacherCanManageTopic = "TeacherCanManageTopic";
        public const string TeacherCanManageClass = "TeacherCanManageClass";
        public const string TeacherCanManageClassResource = "TeacherCanManageClassResource";
        public const string TeacherCanViewAndGradeSubmission = "TeacherCanViewAndGradeSubmission";
        public const string TeacherCanRecordClassMark = "TeacherCanRecordClassMark";
        public const string TeacherCanPropagateToDisciplineMark = "TeacherCanPropagateToDisciplineMark";

        // Student policies
        public const string StudentOwnsData = "StudentOwnsData";
        public const string StudentCanSubmitToClass = "StudentCanSubmitToClass";
        public const string StudentCanDownloadClassResource = "StudentCanDownloadClassResource";
        public const string StudentCanViewOwnMarks = "StudentCanViewOwnMarks";
        public const string StudentCanViewOwnSubmissions = "StudentCanViewOwnSubmissions";
        public const string StudentCanViewOwnRatings = "StudentCanViewOwnRatings";
        public const string StudentCanAccessDiscipline = "StudentCanAccessDiscipline";
    }
}


