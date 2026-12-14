BEGIN;

DO $guard$
BEGIN
    IF EXISTS (
        SELECT 1
        FROM pg_class AS relation
        JOIN pg_namespace AS schema ON schema.oid = relation.relnamespace
        WHERE schema.nspname = 'foodshareusa'
            AND relation.relkind IN ('r', 'p', 'v', 'm', 'f')
    ) THEN
        RAISE EXCEPTION 'The foodshareusa schema already contains tables or views; refusing to initialize over existing data.';
    END IF;
END $guard$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'foodshareusa') THEN
        CREATE SCHEMA foodshareusa;
    END IF;
END $EF$;


CREATE TABLE foodshareusa."AspNetRoles" (
    "Id" text NOT NULL,
    "Name" character varying(256),
    "NormalizedName" character varying(256),
    "ConcurrencyStamp" text,
    CONSTRAINT "PK_AspNetRoles" PRIMARY KEY ("Id")
);


CREATE TABLE foodshareusa."AspNetUsers" (
    "Id" text NOT NULL,
    "DisplayName" character varying(200),
    "Address" character varying(400),
    "Vehicle" character varying(200),
    "AvatarBytes" bytea,
    "AvatarContentType" character varying(100),
    "AvatarUpdatedAt" timestamp with time zone,
    "UserName" character varying(256),
    "NormalizedUserName" character varying(256),
    "Email" character varying(256),
    "NormalizedEmail" character varying(256),
    "EmailConfirmed" boolean NOT NULL,
    "PasswordHash" text,
    "SecurityStamp" text,
    "ConcurrencyStamp" text,
    "PhoneNumber" text,
    "PhoneNumberConfirmed" boolean NOT NULL,
    "TwoFactorEnabled" boolean NOT NULL,
    "LockoutEnd" timestamp with time zone,
    "LockoutEnabled" boolean NOT NULL,
    "AccessFailedCount" integer NOT NULL,
    CONSTRAINT "PK_AspNetUsers" PRIMARY KEY ("Id")
);


CREATE TABLE foodshareusa."Crews" (
    "Id" uuid NOT NULL,
    "Name" character varying(80) NOT NULL,
    "Members" text NOT NULL,
    "OwnerId" uuid NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_Crews" PRIMARY KEY ("Id")
);


CREATE TABLE foodshareusa."DriverAvailability" (
    "DriverId" uuid NOT NULL,
    "Latitude" double precision NOT NULL,
    "Longitude" double precision NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_DriverAvailability" PRIMARY KEY ("DriverId")
);


CREATE TABLE foodshareusa."DriverLocations" (
    "Id" uuid NOT NULL,
    "DriverId" uuid NOT NULL,
    "OrderId" uuid NOT NULL,
    "Latitude" double precision NOT NULL,
    "Longitude" double precision NOT NULL,
    "Timestamp" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_DriverLocations" PRIMARY KEY ("Id")
);


CREATE TABLE foodshareusa."DriverOffers" (
    "Id" uuid NOT NULL,
    "OrderId" uuid NOT NULL,
    "DriverId" uuid NOT NULL,
    "OfferedAt" timestamp with time zone NOT NULL,
    "Status" text NOT NULL,
    CONSTRAINT "PK_DriverOffers" PRIMARY KEY ("Id")
);


CREATE TABLE foodshareusa."MenuItems" (
    "Id" uuid NOT NULL,
    "RestaurantId" uuid NOT NULL,
    "Name" text NOT NULL,
    "Description" text NOT NULL,
    "Price" numeric(18,2) NOT NULL,
    "Weight" numeric(18,2) NOT NULL,
    "Category" text NOT NULL,
    "IsAvailable" boolean NOT NULL,
    CONSTRAINT "PK_MenuItems" PRIMARY KEY ("Id")
);


CREATE TABLE foodshareusa."OrderItems" (
    "Id" uuid NOT NULL,
    "OrderId" uuid NOT NULL,
    "RestaurantId" uuid NOT NULL,
    "MenuItemId" uuid NOT NULL,
    "RestaurantName" text NOT NULL,
    "Name" text NOT NULL,
    "UnitPrice" numeric(18,2) NOT NULL,
    "Quantity" integer NOT NULL,
    CONSTRAINT "PK_OrderItems" PRIMARY KEY ("Id")
);


CREATE TABLE foodshareusa."Orders" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "Status" text NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "TotalPrice" numeric(18,2) NOT NULL,
    "PickupAddress_Street" text,
    "PickupAddress_City" text,
    "PickupAddress_State" text,
    "PickupAddress_PostalCode" text,
    "PickupAddress_Country" text,
    "PickupLatitude" double precision,
    "PickupLongitude" double precision,
    "PaymentStatus" text NOT NULL,
    "DriverAssignment_DriverId" uuid,
    "DriverAssignment_AssignedAt" timestamp with time zone,
    "CustomerId" integer,
    CONSTRAINT "PK_Orders" PRIMARY KEY ("Id")
);


CREATE TABLE foodshareusa."Payments" (
    "IdempotencyKey" character varying(200) NOT NULL,
    "PaymentId" uuid NOT NULL,
    "OrderId" uuid NOT NULL,
    "Status" text NOT NULL,
    "PaymentMethod" text NOT NULL,
    "ProcessedAt" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_Payments" PRIMARY KEY ("IdempotencyKey")
);


CREATE TABLE foodshareusa."PickupSchedules" (
    "Id" uuid NOT NULL,
    "OwnerId" uuid NOT NULL,
    "RestaurantId" uuid NOT NULL,
    "RestaurantName" character varying(200) NOT NULL,
    "RestaurantAddress" character varying(300) NOT NULL,
    "Frequency" character varying(20) NOT NULL,
    "Days" text NOT NULL,
    "StartDate" timestamp with time zone NOT NULL,
    "DeliveryTime" interval NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_PickupSchedules" PRIMARY KEY ("Id")
);


CREATE TABLE foodshareusa."RefreshTokens" (
    "Id" text NOT NULL,
    "UserId" text NOT NULL,
    "Token" character varying(200) NOT NULL,
    "ExpiresAt" timestamp with time zone NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "RevokedAt" timestamp with time zone,
    CONSTRAINT "PK_RefreshTokens" PRIMARY KEY ("Id")
);


CREATE TABLE foodshareusa."Restaurants" (
    "Id" uuid NOT NULL,
    "Name" text NOT NULL,
    "Description" text NOT NULL,
    "Address" text NOT NULL,
    "Availability" text NOT NULL,
    "Latitude" double precision NOT NULL,
    "Longitude" double precision NOT NULL,
    CONSTRAINT "PK_Restaurants" PRIMARY KEY ("Id")
);


CREATE TABLE foodshareusa."AspNetRoleClaims" (
    "Id" integer GENERATED BY DEFAULT AS IDENTITY,
    "RoleId" text NOT NULL,
    "ClaimType" text,
    "ClaimValue" text,
    CONSTRAINT "PK_AspNetRoleClaims" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AspNetRoleClaims_AspNetRoles_RoleId" FOREIGN KEY ("RoleId") REFERENCES foodshareusa."AspNetRoles" ("Id") ON DELETE CASCADE
);


CREATE TABLE foodshareusa."AspNetUserClaims" (
    "Id" integer GENERATED BY DEFAULT AS IDENTITY,
    "UserId" text NOT NULL,
    "ClaimType" text,
    "ClaimValue" text,
    CONSTRAINT "PK_AspNetUserClaims" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AspNetUserClaims_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES foodshareusa."AspNetUsers" ("Id") ON DELETE CASCADE
);


CREATE TABLE foodshareusa."AspNetUserLogins" (
    "LoginProvider" text NOT NULL,
    "ProviderKey" text NOT NULL,
    "ProviderDisplayName" text,
    "UserId" text NOT NULL,
    CONSTRAINT "PK_AspNetUserLogins" PRIMARY KEY ("LoginProvider", "ProviderKey"),
    CONSTRAINT "FK_AspNetUserLogins_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES foodshareusa."AspNetUsers" ("Id") ON DELETE CASCADE
);


CREATE TABLE foodshareusa."AspNetUserRoles" (
    "UserId" text NOT NULL,
    "RoleId" text NOT NULL,
    CONSTRAINT "PK_AspNetUserRoles" PRIMARY KEY ("UserId", "RoleId"),
    CONSTRAINT "FK_AspNetUserRoles_AspNetRoles_RoleId" FOREIGN KEY ("RoleId") REFERENCES foodshareusa."AspNetRoles" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_AspNetUserRoles_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES foodshareusa."AspNetUsers" ("Id") ON DELETE CASCADE
);


CREATE TABLE foodshareusa."AspNetUserTokens" (
    "UserId" text NOT NULL,
    "LoginProvider" text NOT NULL,
    "Name" text NOT NULL,
    "Value" text,
    CONSTRAINT "PK_AspNetUserTokens" PRIMARY KEY ("UserId", "LoginProvider", "Name"),
    CONSTRAINT "FK_AspNetUserTokens_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES foodshareusa."AspNetUsers" ("Id") ON DELETE CASCADE
);


CREATE INDEX "IX_AspNetRoleClaims_RoleId" ON foodshareusa."AspNetRoleClaims" ("RoleId");


CREATE UNIQUE INDEX "RoleNameIndex" ON foodshareusa."AspNetRoles" ("NormalizedName");


CREATE INDEX "IX_AspNetUserClaims_UserId" ON foodshareusa."AspNetUserClaims" ("UserId");


CREATE INDEX "IX_AspNetUserLogins_UserId" ON foodshareusa."AspNetUserLogins" ("UserId");


CREATE INDEX "IX_AspNetUserRoles_RoleId" ON foodshareusa."AspNetUserRoles" ("RoleId");


CREATE INDEX "EmailIndex" ON foodshareusa."AspNetUsers" ("NormalizedEmail");


CREATE UNIQUE INDEX "UserNameIndex" ON foodshareusa."AspNetUsers" ("NormalizedUserName");


CREATE INDEX "IX_DriverAvailability_UpdatedAt" ON foodshareusa."DriverAvailability" ("UpdatedAt");


CREATE INDEX "IX_DriverLocations_DriverId_Timestamp" ON foodshareusa."DriverLocations" ("DriverId", "Timestamp");


CREATE INDEX "IX_DriverLocations_OrderId_Timestamp" ON foodshareusa."DriverLocations" ("OrderId", "Timestamp");


CREATE INDEX "IX_DriverOffers_DriverId_Status_OfferedAt" ON foodshareusa."DriverOffers" ("DriverId", "Status", "OfferedAt");


CREATE UNIQUE INDEX "IX_DriverOffers_OrderId_DriverId" ON foodshareusa."DriverOffers" ("OrderId", "DriverId");


CREATE INDEX "IX_MenuItems_RestaurantId" ON foodshareusa."MenuItems" ("RestaurantId");


CREATE INDEX "IX_OrderItems_OrderId" ON foodshareusa."OrderItems" ("OrderId");


CREATE INDEX "IX_Payments_OrderId" ON foodshareusa."Payments" ("OrderId");


CREATE INDEX "IX_PickupSchedules_OwnerId" ON foodshareusa."PickupSchedules" ("OwnerId");


CREATE UNIQUE INDEX "IX_RefreshTokens_Token" ON foodshareusa."RefreshTokens" ("Token");


CREATE INDEX "IX_RefreshTokens_UserId" ON foodshareusa."RefreshTokens" ("UserId");

COMMIT;
