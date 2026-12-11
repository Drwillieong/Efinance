
-- 1. Users table
CREATE TABLE Users (
    UserId INT IDENTITY(1,1) PRIMARY KEY,
    Username NVARCHAR(100) NOT NULL UNIQUE,
    Password NVARCHAR(500) NOT NULL,
    FullName NVARCHAR(200) NOT NULL,
    Role NVARCHAR(50) NOT NULL DEFAULT 'Employee',
    IsActive BIT NOT NULL DEFAULT 1,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    FailedAttempts INT NOT NULL DEFAULT 0,
    LockoutUntil DATETIME2 NULL
);

-- 2. AppResources table
CREATE TABLE AppResources (
    AppId INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(200) NOT NULL,
    Description NVARCHAR(MAX) NULL,
    ResourceType NVARCHAR(50) NOT NULL DEFAULT 'Link',
    Path NVARCHAR(2048) NOT NULL,
    FileExtension NVARCHAR(20) NULL,
    Category NVARCHAR(100) NOT NULL DEFAULT 'General',
    IconPath NVARCHAR(2048) NULL,
    IsActive BIT NOT NULL DEFAULT 1,
    DisplayOrder INT NOT NULL DEFAULT 0,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

-- 3. UserFavorites table
CREATE TABLE UserFavorites (
    UserId INT NOT NULL,
    AppId INT NOT NULL,

    CONSTRAINT PK_UserFavorites
        PRIMARY KEY (UserId, AppId),

    CONSTRAINT FK_UserFavorites_Users
        FOREIGN KEY (UserId)
        REFERENCES Users(UserId)
        ON DELETE CASCADE,

    CONSTRAINT FK_UserFavorites_AppResources
        FOREIGN KEY (AppId)
        REFERENCES AppResources(AppId)
        ON DELETE CASCADE
);

-- 4. LayoutSettings table
CREATE TABLE LayoutSettings (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Section NVARCHAR(50) NOT NULL UNIQUE,
    Mode NVARCHAR(50) NOT NULL DEFAULT 'Grid',
    Columns INT NOT NULL DEFAULT 5,
    Density NVARCHAR(50) NOT NULL DEFAULT 'Comfortable',
    TileSize INT NOT NULL DEFAULT 150,
    Spacing INT NOT NULL DEFAULT 12,
    ShowDescription BIT NOT NULL DEFAULT 1,
    ShowImage BIT NOT NULL DEFAULT 1,
    ShowCategory BIT NOT NULL DEFAULT 1,
    SortBy NVARCHAR(50) NOT NULL DEFAULT 'DisplayOrder'
);
