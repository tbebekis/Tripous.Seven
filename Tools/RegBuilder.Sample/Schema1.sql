/*
Table: SYS_APP_USER
Reference
*/
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY,
    UserName @NVARCHAR(64) @NOT_NULL,
    FullName @NVARCHAR(96) @NOT_NULL,
    IsActive @BOOL @NOT_NULL
);

/*
Module: ResourceCategory
AppModule: Resources
Table: ResourceCategory
IsLookup
*/
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY,
    Code @NVARCHAR(24) @NOT_NULL, -- [Required, ReadOnlyEdit]
    Name @NVARCHAR(96) @NOT_NULL,
    RequiresApproval @BOOL DEFAULT 0 @NOT_NULL,

    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code)
);

/*
Module: Resource
AppModule: Resources
FilterFields: Code, Name, ResourceCategory__Name
Table: Resource
FieldGroups: Details
*/
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY,
    Code @NVARCHAR(24) @NOT_NULL, -- Code RES-XXXXXX; [ReadOnlyUI]
    Name @NVARCHAR(96) @NOT_NULL,
    ResourceCategoryId @NVARCHAR(40) @NOT_NULL, -- Lookup
    IsActive @BOOL DEFAULT 1 @NOT_NULL,
    Location @NVARCHAR(96) @NULL, -- Group Details
    Capacity int @NULL, -- Group Details
    Description @NBLOB_TEXT @NULL, -- LargeMemo; Group Details

    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code),
    FOREIGN KEY (ResourceCategoryId) REFERENCES ResourceCategory(Id)
);

/*
Module: Reservation ReservationDataModule
AppModule: Reservations
Code: Draft RSV-YYYY-XXXXXX
FilterFields: Code, Purpose, StartsAt, EndsAt, ReservationStatus
Table: Reservation
FieldGroups: Schedule, Notes
*/
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY,
    Code @NVARCHAR(40) @NOT_NULL, -- [ReadOnlyUI]
    RequestedByUserId @NVARCHAR(40) @NOT_NULL, -- Lookup SYS_APP_USER; TitleKey Requested By
    Purpose @NVARCHAR(128) @NOT_NULL,
    StartsAt @DATE_TIME @NOT_NULL, -- Group Schedule
    EndsAt @DATE_TIME @NOT_NULL, -- Group Schedule
    ReservationStatusId int @NOT_NULL, -- Enum ReservationStatus; [ReadOnlyUI]
    Notes @NBLOB_TEXT @NULL, -- Memo; Group Notes

    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code),
    CONSTRAINT CK_{TableName}_Schedule CHECK (EndsAt > StartsAt),
    FOREIGN KEY (RequestedByUserId) REFERENCES SYS_APP_USER(Id)
);

/*
Table: ReservationLine
*/
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY,
    ReservationId @NVARCHAR(40) @NOT_NULL, -- Master; [Hidden]
    ResourceId @NVARCHAR(40) @NOT_NULL, -- Locator Resource
    ResourceName @NVARCHAR(96) @NULL, -- Snapshot Resource.Name; [ReadOnlyUI]
    AssignedToUserId @NVARCHAR(40) @NOT_NULL, -- Lookup SYS_APP_USER; TitleKey Assigned To -- On insert, defaults to Reservation.RequestedByUserId and can be changed for this line.
    PreparationMinutes int DEFAULT 0 @NOT_NULL,
    RecoveryMinutes int DEFAULT 0 @NOT_NULL,
    Instructions @NBLOB_TEXT @NULL, -- Memo

    CONSTRAINT CK_{TableName}_PreparationMinutes CHECK (PreparationMinutes >= 0),
    CONSTRAINT CK_{TableName}_RecoveryMinutes CHECK (RecoveryMinutes >= 0),
    FOREIGN KEY (ReservationId) REFERENCES Reservation(Id),
    FOREIGN KEY (ResourceId) REFERENCES Resource(Id),
    FOREIGN KEY (AssignedToUserId) REFERENCES SYS_APP_USER(Id)
);
