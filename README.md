[MyPhamStore.sql](https://github.com/user-attachments/files/26137183/MyPhamStore.sql)
-- Bước 0: Xóa database cũ (nếu có) và tạo mới
-- Hãy chắc chắn rằng bạn đã ngắt kết nối với database MyPhamStore
USE master;
GO

IF DB_ID('MyPhamStore') IS NOT NULL
BEGIN
    ALTER DATABASE MyPhamStore SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE MyPhamStore;
END
GO

-- Tạo mới database
CREATE DATABASE MyPhamStore;
GO

-- Sử dụng database vừa tạo
USE MyPhamStore;
GO

-- 1. CÁC BẢNG NỀN TẢNG (CORE ENTITIES)
CREATE TABLE Account (
    accountId INT IDENTITY(1,1) PRIMARY KEY,
    username NVARCHAR(50) NOT NULL UNIQUE,
    password NVARCHAR(255) NOT NULL,
    email NVARCHAR(100) NOT NULL UNIQUE,
    role NVARCHAR(20) NOT NULL CHECK (role IN ('Customer','Admin','Staff','Shipper')),
    status NVARCHAR(20) NOT NULL DEFAULT 'Active',
    createdAt DATETIME DEFAULT GETDATE()
);

CREATE TABLE UserProfile (
    profileId INT IDENTITY(1,1) PRIMARY KEY,
    accountId INT NOT NULL UNIQUE,
    name NVARCHAR(150),
    phone NVARCHAR(20),
    address NVARCHAR(255),
    birthDate DATE NULL,
    skinType NVARCHAR(50),
    concerns NVARCHAR(255),
    favoriteBrands NVARCHAR(255),
    FOREIGN KEY(accountId) REFERENCES Account(accountId) ON DELETE CASCADE
);

CREATE TABLE ShipperProfile (
    shipperId INT IDENTITY(1,1) PRIMARY KEY,
    accountId INT NOT NULL UNIQUE,
    name NVARCHAR(150),
    phone NVARCHAR(20),
    vehicleInfo NVARCHAR(100),
    currentLocation NVARCHAR(100),
    FOREIGN KEY(accountId) REFERENCES Account(accountId) ON DELETE CASCADE
);

CREATE TABLE Brand (
    brandId INT IDENTITY(1,1) PRIMARY KEY,
    brandName NVARCHAR(100) NOT NULL,
    country NVARCHAR(100),
    description NVARCHAR(500),
    logoUrl NVARCHAR(255),
    status NVARCHAR(20) DEFAULT 'Active'
);

CREATE TABLE Category (
    categoryId INT IDENTITY(1,1) PRIMARY KEY,
    name NVARCHAR(100) NOT NULL UNIQUE,
    description NVARCHAR(255)
);

CREATE TABLE DiscountCode (
    discountCodeId INT IDENTITY(1,1) PRIMARY KEY,
    code NVARCHAR(50) NOT NULL UNIQUE,
    description NVARCHAR(255),
    discountPercent FLOAT CHECK (discountPercent BETWEEN 0 AND 100),
    minOrderAmount DECIMAL(12,2) DEFAULT 0,
    startDate DATE NULL,
    endDate DATE NULL,
    status NVARCHAR(20) CHECK (status IN (N'Hoạt động','Hết hạn','Tạm dừng')) DEFAULT N'Hoạt động'
);
GO

CREATE TABLE LoyaltyTier (
    tierId INT IDENTITY(1,1) PRIMARY KEY,
    name NVARCHAR(50) NOT NULL,
    minPoints INT NOT NULL,
    discountRate FLOAT DEFAULT 0.0,
    upgradeCriteria NVARCHAR(255)
);
GO

-- 2. CÁC BẢNG VỀ SẢN PHẨM (PRODUCT MANAGEMENT)
CREATE TABLE Product (
    productId INT IDENTITY(1,1) PRIMARY KEY,
    name NVARCHAR(150) NOT NULL,
    description NVARCHAR(MAX),
    price DECIMAL(12,2) NOT NULL CHECK (price > 0),
    stock INT NOT NULL CHECK (stock >= 0),
    imageUrl NVARCHAR(255),
    status NVARCHAR(20) NOT NULL CHECK (status IN ('Available','OutOfStock')),
    categoryId INT,
    brandId INT,
    createdAt DATETIME DEFAULT GETDATE(),
    costPrice DECIMAL(12,2),
    weight DECIMAL(8,2),
    origin NVARCHAR(100),
    updatedAt DATETIME DEFAULT GETDATE(),
    FOREIGN KEY(categoryId) REFERENCES Category(categoryId),
    FOREIGN KEY(brandId) REFERENCES Brand(brandId)
);

CREATE TABLE ProductAttributes (
    productId INT PRIMARY KEY,
    suitableSkinType NVARCHAR(50),
    targetConcern NVARCHAR(100),
    productType NVARCHAR(100),
    expiryDate DATE,
    FOREIGN KEY(productId) REFERENCES Product(productId) ON DELETE CASCADE
);

CREATE TABLE ProductImage (
    imageId INT IDENTITY(1,1) PRIMARY KEY,
    productId INT NOT NULL,
    imageUrl NVARCHAR(255),
    isPrimary BIT DEFAULT 0,
    FOREIGN KEY(productId) REFERENCES Product(productId) ON DELETE CASCADE
);

CREATE TABLE ProductRanking (
    productId INT PRIMARY KEY,
    views INT DEFAULT 0,
    purchases INT DEFAULT 0,
    averageRating FLOAT DEFAULT 0,
    lastUpdated DATETIME DEFAULT GETDATE(),
    FOREIGN KEY(productId) REFERENCES Product(productId)
);

CREATE TABLE Review (
    reviewId INT IDENTITY(1,1) PRIMARY KEY,
    accountId INT NOT NULL,
    productId INT NOT NULL,
    rating INT CHECK (rating BETWEEN 1 AND 5),
    comment NVARCHAR(1000),
    reviewDate DATETIME DEFAULT GETDATE(),
    FOREIGN KEY(accountId) REFERENCES Account(accountId),
    FOREIGN KEY(productId) REFERENCES Product(productId)
);

CREATE TABLE UserBehavior (
    behaviorId INT IDENTITY(1,1) PRIMARY KEY,
    accountId INT NOT NULL,
    productId INT NOT NULL,
    actionType NVARCHAR(20) CHECK (actionType IN ('View','AddToCart','Purchase','Review')),
    actionDate DATETIME DEFAULT GETDATE(),
    FOREIGN KEY(accountId) REFERENCES Account(accountId),
    FOREIGN KEY(productId) REFERENCES Product(productId)
);

CREATE TABLE Recommendation (
    recommendationId INT IDENTITY(1,1) PRIMARY KEY,
    accountId INT NOT NULL,
    productId INT NOT NULL,
    reason NVARCHAR(255) NOT NULL,
    sourceType NVARCHAR(20),
    confidenceScore FLOAT,
    FOREIGN KEY(accountId) REFERENCES Account(accountId),
    FOREIGN KEY(productId) REFERENCES Product(productId)
);

CREATE TABLE Wishlist (
    wishlistId INT IDENTITY(1,1) PRIMARY KEY,
    accountId INT NOT NULL UNIQUE,
    createdAt DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (accountId) REFERENCES Account(accountId) ON DELETE CASCADE
);

CREATE TABLE WishlistItem (
    wishlistItemId INT IDENTITY(1,1) PRIMARY KEY,
    wishlistId INT NOT NULL,
    productId INT NOT NULL,
    addedDate DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (wishlistId) REFERENCES Wishlist(wishlistId) ON DELETE CASCADE,
    FOREIGN KEY (productId) REFERENCES Product(productId),
    UNIQUE (wishlistId, productId)
);
GO

-- 3. CÁC BẢNG GIAO DỊCH (TRANSACTION)
CREATE TABLE Cart (
    cartId INT IDENTITY(1,1) PRIMARY KEY,
    accountId INT UNIQUE,
    createdAt DATETIME DEFAULT GETDATE(),
    FOREIGN KEY(accountId) REFERENCES Account(accountId) ON DELETE CASCADE
);

CREATE TABLE CartItem (
    cartItemId INT IDENTITY(1,1) PRIMARY KEY,
    cartId INT NOT NULL,
    productId INT NOT NULL,
    quantity INT NOT NULL CHECK (quantity > 0),
    FOREIGN KEY(cartId) REFERENCES Cart(cartId) ON DELETE CASCADE,
    FOREIGN KEY(productId) REFERENCES Product(productId)
);
GO

CREATE TABLE [Order] (
    orderId INT IDENTITY(1,1) PRIMARY KEY,
    accountId INT NOT NULL,
    orderDate DATETIME DEFAULT GETDATE(),
    status NVARCHAR(20) NOT NULL CHECK (status IN ('Pending','Paid','Shipped','Delivered','Cancelled')),
    totalAmount DECIMAL(12,2) DEFAULT 0,
    shippingAddress NVARCHAR(255),
    discountCodeId INT NULL,
    assignedShipperId INT NULL,
    shippingFee DECIMAL(12,2) DEFAULT 0,
    note NVARCHAR(255) NULL,
    paymentStatus NVARCHAR(20) DEFAULT 'Unpaid',
    FOREIGN KEY(accountId) REFERENCES Account(accountId),
    FOREIGN KEY(discountCodeId) REFERENCES DiscountCode(discountCodeId),
    FOREIGN KEY(assignedShipperId) REFERENCES ShipperProfile(shipperId)
);

CREATE TABLE OrderDetail (
    orderDetailId INT IDENTITY(1,1) PRIMARY KEY,
    orderId INT NOT NULL,
    productId INT NOT NULL,
    quantity INT NOT NULL CHECK (quantity > 0),
    unitPrice DECIMAL(12,2) NOT NULL CHECK (unitPrice > 0),
    FOREIGN KEY(orderId) REFERENCES [Order](orderId) ON DELETE CASCADE,
    FOREIGN KEY(productId) REFERENCES Product(productId)
);

CREATE TABLE Payment (
    paymentId INT IDENTITY(1,1) PRIMARY KEY,
    orderId INT UNIQUE,
    paymentMethod NVARCHAR(20) CHECK (paymentMethod IN ('COD','CreditCard','EWallet')),
    paymentDate DATETIME DEFAULT GETDATE(),
    status NVARCHAR(20) CHECK (status IN ('Success','Failed')),
    transactionCode NVARCHAR(100),
    amount DECIMAL(12,2),
    gateway NVARCHAR(50),
    FOREIGN KEY(orderId) REFERENCES [Order](orderId) ON DELETE CASCADE
);

CREATE TABLE Invoice (
    invoiceId INT PRIMARY KEY IDENTITY,
    orderId INT NOT NULL,
    issueDate DATETIME DEFAULT GETDATE(),
    vat DECIMAL(5,2) DEFAULT 10,
    totalAmount DECIMAL(12,2),
    FOREIGN KEY (orderId) REFERENCES [Order](orderId)
);

CREATE TABLE VoucherUsageHistory (
    usageId INT PRIMARY KEY IDENTITY,
    accountId INT NOT NULL,
    discountCodeId INT NOT NULL,
    orderId INT NOT NULL,
    usedDate DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (accountId) REFERENCES Account(accountId),
    FOREIGN KEY (discountCodeId) REFERENCES DiscountCode(discountCodeId),
    FOREIGN KEY (orderId) REFERENCES [Order](orderId)
);

CREATE TABLE ReturnRequest (
    returnId INT PRIMARY KEY IDENTITY,
    orderId INT NOT NULL,
    accountId INT NOT NULL,
    reason NVARCHAR(255),
    status NVARCHAR(20) CHECK (status IN (N'Chờ duyệt', N'Đã duyệt', N'Đã hoàn tất', N'Từ chối')),
    requestDate DATETIME DEFAULT GETDATE(),
    processedBy INT NULL,
    FOREIGN KEY (orderId) REFERENCES [Order](orderId),
    FOREIGN KEY (accountId) REFERENCES Account(accountId),
    FOREIGN KEY (processedBy) REFERENCES Account(accountId)
);

CREATE TABLE ShippingCompany (
    shippingCompanyId INT PRIMARY KEY IDENTITY,
    companyName NVARCHAR(100),
    hotline NVARCHAR(20),
    feePerKm DECIMAL(10,2),
    website NVARCHAR(100),
    status NVARCHAR(20) CHECK (status IN (N'Hoạt động', N'Ngưng hợp tác')) DEFAULT N'Hoạt động'
);
GO

CREATE TABLE Shipment (
    shipmentId INT PRIMARY KEY IDENTITY,
    orderId INT NOT NULL,
    shippingCompanyId INT NOT NULL,
    trackingCode NVARCHAR(50) UNIQUE,
    shipDate DATETIME DEFAULT GETDATE(),
    estimatedDeliveryDate DATETIME NULL,
    actualDeliveryDate DATETIME NULL,
    shipperId INT NULL,
    status NVARCHAR(30) CHECK (status IN (N'Chờ xử lý', N'Đang giao', N'Đã giao', N'Hoàn hàng', N'Giao thất bại')),
    createdAt DATETIME DEFAULT GETDATE(),
    note NVARCHAR(255),
    FOREIGN KEY (orderId) REFERENCES [Order](orderId),
    FOREIGN KEY (shippingCompanyId) REFERENCES ShippingCompany(shippingCompanyId)
);

CREATE TABLE ShippingHistory (
    historyId INT PRIMARY KEY IDENTITY,
    shipmentId INT NOT NULL,
    oldStatus NVARCHAR(30),
    newStatus NVARCHAR(30) NOT NULL,
    changedAt DATETIME DEFAULT GETDATE(),
    note NVARCHAR(255) NULL,
    FOREIGN KEY (shipmentId) REFERENCES Shipment(shipmentId) ON DELETE CASCADE
);


-- 4. CÁC BẢNG QUẢN LÝ KHO (INVENTORY/SUPPLY CHAIN)
CREATE TABLE Supplier (
    supplierId INT PRIMARY KEY IDENTITY,
    supplierName NVARCHAR(150) NOT NULL,
    contactName NVARCHAR(100),
    phone NVARCHAR(20),
    email NVARCHAR(100),
    address NVARCHAR(255),
    country NVARCHAR(100),
    status NVARCHAR(20) DEFAULT 'Active',
    createdAt DATETIME DEFAULT GETDATE()
);
GO

CREATE TABLE Warehouse (
    warehouseId INT PRIMARY KEY IDENTITY,
    warehouseName NVARCHAR(100) NOT NULL,
    location NVARCHAR(255),
    managerId INT NULL,
    capacity INT,
    createdAt DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (managerId) REFERENCES Account(accountId)
);
GO

CREATE TABLE ImportReceipt (
    importId INT PRIMARY KEY IDENTITY,
    supplierId INT NOT NULL,
    staffId INT NOT NULL,
    importDate DATETIME DEFAULT GETDATE(),
    totalAmount DECIMAL(12,2) DEFAULT 0,
    note NVARCHAR(500),
    FOREIGN KEY(supplierId) REFERENCES Supplier(supplierId),
    FOREIGN KEY(staffId) REFERENCES Account(accountId)
);
GO

CREATE TABLE ImportReceiptDetail (
    importDetailId INT PRIMARY KEY IDENTITY,
    importId INT NOT NULL,
    productId INT NOT NULL,
    quantity INT NOT NULL CHECK (quantity > 0),
    unitCost DECIMAL(12,2) CHECK (unitCost > 0),
    FOREIGN KEY(importId) REFERENCES ImportReceipt(importId) ON DELETE CASCADE,
    FOREIGN KEY(productId) REFERENCES Product(productId)
);
GO

CREATE TABLE StockTransaction (
    transactionId INT PRIMARY KEY IDENTITY,
    productId INT NOT NULL,
    warehouseId INT NOT NULL,
    quantityChange INT NOT NULL,
    transactionType NVARCHAR(20) CHECK (transactionType IN ('Nhập kho', 'Xuất kho')),
    relatedId INT NULL,
    note NVARCHAR(255),
    transactionDate DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (productId) REFERENCES Product(productId),
    FOREIGN KEY (warehouseId) REFERENCES Warehouse(warehouseId)
);

CREATE TABLE CostOfGoodsSoldLog (
    cogsLogId INT IDENTITY(1,1) PRIMARY KEY,
    productId INT NOT NULL,
    orderDetailId INT NULL,
    transactionDate DATETIME DEFAULT GETDATE(),
    unitCost DECIMAL(12,2) NOT NULL,
    quantity INT NOT NULL,
    sourceType NVARCHAR(20) CHECK (sourceType IN ('Sale', 'Loss', 'Adjustment')),
    FOREIGN KEY (productId) REFERENCES Product(productId),
    FOREIGN KEY (orderDetailId) REFERENCES OrderDetail(orderDetailId)
);
GO

-- 5. CÁC BẢNG NỘI DUNG VÀ HỖ TRỢ (CONTENT & SUPPORT)
CREATE TABLE BlogCategory (
    blogCategoryId INT IDENTITY(1,1) PRIMARY KEY,
    name NVARCHAR(100) NOT NULL UNIQUE,
    description NVARCHAR(255)
);

CREATE TABLE Blog (
    blogId INT PRIMARY KEY IDENTITY,
    authorId INT NOT NULL,
    title NVARCHAR(255) NOT NULL,
    content NVARCHAR(MAX) NOT NULL,
    status NVARCHAR(20) NOT NULL CHECK (status IN ('Pending', 'Approved', 'Rejected')) DEFAULT 'Pending',
    createdAt DATETIME NOT NULL DEFAULT GETDATE(),
    updatedAt DATETIME NULL,
    FOREIGN KEY (authorId) REFERENCES Account(accountId)
);

CREATE TABLE Blog_BlogCategory (
    blogId INT NOT NULL,
    blogCategoryId INT NOT NULL,
    PRIMARY KEY (blogId, blogCategoryId),
    FOREIGN KEY (blogId) REFERENCES Blog(blogId) ON DELETE CASCADE,
    FOREIGN KEY (blogCategoryId) REFERENCES BlogCategory(blogCategoryId)
);

CREATE TABLE Notification (
    notificationId INT PRIMARY KEY IDENTITY,
    adminId INT NOT NULL,
    blogId INT NOT NULL,
    message NVARCHAR(255) NOT NULL,
    isRead BIT NOT NULL DEFAULT 0,
    createdAt DATETIME NOT NULL DEFAULT GETDATE(),
    FOREIGN KEY (adminId) REFERENCES Account(accountId),
    FOREIGN KEY (blogId) REFERENCES Blog(blogId)
);
GO

CREATE TABLE Lookbook (
    lookbookId INT IDENTITY(1,1) PRIMARY KEY,
    lookbookName NVARCHAR(200) NOT NULL,
    description NVARCHAR(1000),
    imageUrl NVARCHAR(255),
    status NVARCHAR(20) DEFAULT 'Active',
    createdBy INT,
    createdDate DATETIME DEFAULT GETDATE(),
    FOREIGN KEY(createdBy) REFERENCES Account(accountId)
);

CREATE TABLE LookbookProduct (
    lookbookId INT NOT NULL,
    productId INT NOT NULL,
    PRIMARY KEY (lookbookId, productId),
    FOREIGN KEY(lookbookId) REFERENCES Lookbook(lookbookId),
    FOREIGN KEY(productId) REFERENCES Product(productId)
);

CREATE TABLE SupportTicket (
    ticketId INT PRIMARY KEY IDENTITY,
    accountId INT NOT NULL,
    staffId INT NULL,
    subject NVARCHAR(200),
    description NVARCHAR(MAX),
    status NVARCHAR(20) CHECK (status IN (N'Mới', N'Đang xử lý', N'Hoàn tất', N'Đã đóng')) DEFAULT N'Mới',
    createdAt DATETIME DEFAULT GETDATE(),
    closedAt DATETIME NULL,
    FOREIGN KEY (accountId) REFERENCES Account(accountId),
    FOREIGN KEY (staffId) REFERENCES Account(accountId)
);
GO

CREATE TABLE ChatMessage (
    messageId INT PRIMARY KEY IDENTITY,
    ticketId INT NOT NULL,
    senderId INT NOT NULL,
    receiverId INT NOT NULL,
    message NVARCHAR(MAX),
    sentAt DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (ticketId) REFERENCES SupportTicket(ticketId) ON DELETE CASCADE,
    FOREIGN KEY (senderId) REFERENCES Account(accountId),
    FOREIGN KEY (receiverId) REFERENCES Account(accountId)
);


-- 6. CÁC BẢNG LOG, BÁO CÁO, VÀ KHÁC (LOGS, REPORTING, OTHERS)
CREATE TABLE CustomerSurvey (
    surveyId INT IDENTITY(1,1) PRIMARY KEY,
    accountId INT UNIQUE,
    gender NVARCHAR(10),
    birthYear INT CHECK (birthYear BETWEEN 1900 AND YEAR(GETDATE())),
    skinType NVARCHAR(50),
    concerns NVARCHAR(255),
    favoriteBrands NVARCHAR(255),
    preferredProductTypes NVARCHAR(255),
    surveyDate DATETIME DEFAULT GETDATE(),
    lastUpdated DATETIME DEFAULT GETDATE(),
    FOREIGN KEY(accountId) REFERENCES Account(accountId) ON DELETE CASCADE
);

CREATE TABLE NotificationPreference (
    accountId INT PRIMARY KEY,
    emailMarketing BIT DEFAULT 1,
    smsUpdates BIT DEFAULT 1,
    orderAlerts BIT DEFAULT 1,
    FOREIGN KEY (accountId) REFERENCES Account(accountId) ON DELETE CASCADE
);

CREATE TABLE LoyaltyPoint (
    pointId INT PRIMARY KEY IDENTITY,
    accountId INT NOT NULL,
    points INT DEFAULT 0,
    lastUpdated DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (accountId) REFERENCES Account(accountId)
);

CREATE TABLE Account_Tier (
    accountId INT PRIMARY KEY,
    tierId INT NOT NULL,
    assignedDate DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (accountId) REFERENCES Account(accountId) ON DELETE CASCADE,
    FOREIGN KEY (tierId) REFERENCES LoyaltyTier(tierId)
);
GO

CREATE TABLE Referral (
    referralId INT PRIMARY KEY IDENTITY,
    referrerId INT NOT NULL,
    referredId INT NOT NULL,
    rewardPoints INT DEFAULT 50,
    createdAt DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (referrerId) REFERENCES Account(accountId),
    FOREIGN KEY (referredId) REFERENCES Account(accountId)
);

CREATE TABLE Feedback (
    feedbackId INT PRIMARY KEY IDENTITY,
    accountId INT NOT NULL,
    rating INT CHECK (rating BETWEEN 1 AND 5),
    content NVARCHAR(500),
    createdAt DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (accountId) REFERENCES Account(accountId)
);

CREATE TABLE Report (
    reportId INT IDENTITY(1,1) PRIMARY KEY,
    type NVARCHAR(50) CHECK (type IN ('Sales','Inventory','UserActivity')),
    generatedDate DATETIME DEFAULT GETDATE(),
    createdBy INT,
    data NVARCHAR(MAX),
    FOREIGN KEY(createdBy) REFERENCES Account(accountId)
);

CREATE TABLE TransactionLog (
    logId INT PRIMARY KEY IDENTITY,
    action NVARCHAR(100),
    tableName NVARCHAR(100),
    recordId INT,
    accountId INT,
    actionTime DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (accountId) REFERENCES Account(accountId)
);

CREATE TABLE AdminActionLog (
    actionId INT PRIMARY KEY IDENTITY,
    adminId INT NOT NULL,
    actionType NVARCHAR(50),
    targetTable NVARCHAR(50),
    targetId INT NULL,
    description NVARCHAR(255),
    createdAt DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (adminId) REFERENCES Account(accountId)
);
GO

---
-- Triggers
---
-- I. TRIGGERS QUẢN LÝ TÀI KHOẢN VÀ CÁ NHÂN HÓA
------------------------------------------------------------------------------------
-- 1. trg_CreateUserProfile_OnAccountInsert (Cốt lõi: Tạo UserProfile Tự động)
IF OBJECT_ID('trg_CreateUserProfile_OnAccountInsert', 'TR') IS NOT NULL DROP TRIGGER trg_CreateUserProfile_OnAccountInsert;
GO
CREATE TRIGGER trg_CreateUserProfile_OnAccountInsert ON Account AFTER INSERT AS
BEGIN 
    SET NOCOUNT ON; 
    INSERT INTO UserProfile (accountId, name, phone, address, birthDate) 
    SELECT i.accountId, N'Người dùng mới', N'0900000000', N'Chưa cập nhật', DATEADD(YEAR, -20, GETDATE()) 
    FROM inserted i 
    WHERE i.role IN ('Customer', 'Shipper'); 
END;
GO

-- 2. trg_CreateWishlist_OnAccountInsert (Bổ sung: Tạo Wishlist cho Customer mới)
IF OBJECT_ID('trg_CreateWishlist_OnAccountInsert', 'TR') IS NOT NULL DROP TRIGGER trg_CreateWishlist_OnAccountInsert;
GO
CREATE TRIGGER trg_CreateWishlist_OnAccountInsert ON Account AFTER INSERT AS
BEGIN SET NOCOUNT ON; INSERT INTO Wishlist (accountId, createdAt) SELECT i.accountId, GETDATE() FROM inserted i WHERE i.role = 'Customer'; END
GO

-- 3. trg_PreventModifyCustomers_UserProfile (Cốt lõi: Ngăn chặn sửa/xóa profile khách hàng)
IF OBJECT_ID('trg_PreventModifyCustomers_UserProfile', 'TR') IS NOT NULL DROP TRIGGER trg_PreventModifyCustomers_UserProfile;
GO
CREATE TRIGGER trg_PreventModifyCustomers_UserProfile ON UserProfile AFTER UPDATE, DELETE AS
BEGIN SET NOCOUNT ON; IF EXISTS (SELECT 1 FROM DELETED D JOIN Account A ON D.accountId = A.accountId WHERE A.role = 'Customer') BEGIN RAISERROR(N'Không được cập nhật hoặc xoá hồ sơ khách hàng trực tiếp.',16,1); ROLLBACK TRANSACTION; RETURN; END END;
GO

-- 4. trg_PreventModifyCustomers_Account (Cốt lõi: Ngăn chặn sửa/xóa tài khoản khách hàng)
IF OBJECT_ID('trg_PreventModifyCustomers_Account', 'TR') IS NOT NULL DROP TRIGGER trg_PreventModifyCustomers_Account;
GO
CREATE TRIGGER trg_PreventModifyCustomers_Account ON Account AFTER UPDATE, DELETE AS
BEGIN SET NOCOUNT ON; IF EXISTS (SELECT 1 FROM DELETED D WHERE D.role = 'Customer') BEGIN RAISERROR(N'Không được cập nhật hoặc xoá tài khoản khách hàng trực tiếp.',16,1); ROLLBACK TRANSACTION; RETURN; END END;
GO


-- II. TRIGGERS QUẢN LÝ KHO HÀNG (STOCK & INVENTORY)
--------------------------------------------------------
-- 5. trg_UpdateStockAfterInsert (Cốt lõi: Cập nhật tồn kho sau khi trừ)
IF OBJECT_ID('trg_CheckStockBeforeInsert', 'TR') IS NOT NULL DROP TRIGGER trg_CheckStockBeforeInsert;
GO
IF OBJECT_ID('trg_UpdateStockAfterInsert', 'TR') IS NOT NULL DROP TRIGGER trg_UpdateStockAfterInsert;
GO
CREATE TRIGGER trg_UpdateStockAfterInsert ON OrderDetail AFTER INSERT AS
BEGIN 
    SET NOCOUNT ON; 
    
    UPDATE P 
    SET P.stock = P.stock - I.quantity 
    FROM Product P 
    JOIN inserted I ON P.productId = I.productId; 
END;
GO

-- 6. trg_RestoreStock_OnOrderCancel (Cốt lõi: Phục hồi tồn kho khi Hủy đơn hàng)
IF OBJECT_ID('trg_RestoreStock_OnOrderCancel', 'TR') IS NOT NULL DROP TRIGGER trg_RestoreStock_OnOrderCancel;
GO
CREATE TRIGGER trg_RestoreStock_OnOrderCancel ON [Order] AFTER UPDATE AS
BEGIN SET NOCOUNT ON; IF EXISTS (SELECT 1 FROM INSERTED I JOIN DELETED D ON I.orderId = D.orderId WHERE I.status = 'Cancelled' AND D.status <> 'Cancelled') BEGIN UPDATE P SET P.stock = P.stock + OD.quantity FROM Product P JOIN OrderDetail OD ON P.productId = OD.productId JOIN INSERTED I ON OD.orderId = I.orderId WHERE I.status = 'Cancelled'; END END;
GO

-- 7. trg_IncreaseStock_OnImport (Cốt lõi: Tăng tồn kho khi Nhập hàng)
IF OBJECT_ID('trg_IncreaseStock_OnImport', 'TR') IS NOT NULL DROP TRIGGER trg_IncreaseStock_OnImport;
GO
CREATE TRIGGER trg_IncreaseStock_OnImport ON ImportReceiptDetail AFTER INSERT AS
BEGIN SET NOCOUNT ON; UPDATE P SET P.stock = P.stock + I.quantity FROM Product P JOIN INSERTED I ON P.productId = I.productId; END;
GO

-- III. TRIGGERS GIAO DỊCH, LOG VÀ HỆ THỐNG
------------------------------------------------
-- 8. trg_CalculateCOGS_OnOrderDetailInsert (Bổ sung: Ghi log COGS khi bán hàng)
IF OBJECT_ID('trg_CalculateCOGS_OnOrderDetailInsert', 'TR') IS NOT NULL DROP TRIGGER trg_CalculateCOGS_OnOrderDetailInsert;
GO
CREATE TRIGGER trg_CalculateCOGS_OnOrderDetailInsert ON OrderDetail AFTER INSERT AS
BEGIN SET NOCOUNT ON; INSERT INTO CostOfGoodsSoldLog (productId, orderDetailId, unitCost, quantity, sourceType) SELECT i.productId, i.orderDetailId, P.costPrice, i.quantity, N'Sale' FROM inserted i JOIN Product P ON i.productId = P.productId; END
GO

-- 9. trg_UpdateLoyaltyTier_OnPointsUpdate (Bổ sung: Cập nhật hạng thành viên)
IF OBJECT_ID('trg_UpdateLoyaltyTier_OnPointsUpdate', 'TR') IS NOT NULL DROP TRIGGER trg_UpdateLoyaltyTier_OnPointsUpdate;
GO
CREATE TRIGGER trg_UpdateLoyaltyTier_OnPointsUpdate ON LoyaltyPoint AFTER INSERT, UPDATE AS
BEGIN
    SET NOCOUNT ON;
    
    WITH CurrentPoints AS (
        SELECT accountId, SUM(points) AS totalPoints FROM LoyaltyPoint GROUP BY accountId HAVING accountId IN (SELECT accountId FROM inserted)
    )
    
    MERGE Account_Tier AS Target
    USING (
        SELECT 
            CP.accountId,
            (SELECT TOP 1 tierId FROM LoyaltyTier WHERE minPoints <= CP.totalPoints ORDER BY minPoints DESC) AS newTierId
        FROM CurrentPoints CP
    ) AS Source (accountId, newTierId)
    ON (Target.accountId = Source.accountId)
    
    WHEN MATCHED AND Target.tierId <> Source.newTierId THEN 
        UPDATE SET Target.tierId = Source.newTierId, Target.assignedDate = GETDATE()
        
    WHEN NOT MATCHED THEN
        INSERT (accountId, tierId) VALUES (Source.accountId, Source.newTierId);
END
GO

-- 10. trg_Shipment_StatusChange (Cốt lõi: Ghi lịch sử vận chuyển)
IF OBJECT_ID('trg_Shipment_StatusChange', 'TR') IS NOT NULL DROP TRIGGER trg_Shipment_StatusChange;
GO
CREATE TRIGGER trg_Shipment_StatusChange ON Shipment AFTER UPDATE AS
BEGIN SET NOCOUNT ON; INSERT INTO ShippingHistory (shipmentId, oldStatus, newStatus, changedAt, note) SELECT i.shipmentId, d.status AS oldStatus, i.status AS newStatus, GETDATE(), N'Ghi nhận tự động khi cập nhật Shipment' FROM inserted i INNER JOIN deleted d ON i.shipmentId = d.shipmentId WHERE ISNULL(i.status,'') <> ISNULL(d.status,''); END;
GO

-- 11. trg_NewBlogNotification (Cốt lõi: Thông báo Admin về Blog mới)
IF OBJECT_ID('trg_NewBlogNotification', 'TR') IS NOT NULL DROP TRIGGER trg_NewBlogNotification;
GO
CREATE TRIGGER trg_NewBlogNotification ON Blog AFTER INSERT AS
BEGIN SET NOCOUNT ON; INSERT INTO Notification (adminId, blogId, message) SELECT accountId, i.blogId, 'Có bài viết mới cần duyệt: ' + i.title FROM Account a CROSS JOIN inserted i WHERE a.role = 'Admin'; END;
GO

---
-- Views
---
-- 1. vw_UserBehaviorSummary (Tổng hợp hành vi người dùng)
CREATE VIEW vw_UserBehaviorSummary AS
SELECT
    UB.accountId,
    SUM(CASE WHEN UB.actionType='View' THEN 1 ELSE 0 END) AS totalViews,
    SUM(CASE WHEN UB.actionType='AddToCart' THEN 1 ELSE 0 END) AS totalAdds,
    SUM(CASE WHEN UB.actionType='Purchase' THEN 1 ELSE 0 END) AS totalPurchases,
    SUM(CASE WHEN UB.actionType='Review' THEN 1 ELSE 0 END) AS totalReviews
FROM UserBehavior UB
GROUP BY UB.accountId;
GO

-- 2. vw_MonthlySalesReport (Báo cáo doanh thu theo tháng)
CREATE VIEW vw_MonthlySalesReport AS
SELECT
    FORMAT(O.orderDate,'yyyy-MM') AS [Month],
    SUM(O.totalAmount) AS TotalRevenue,
    COUNT(O.orderId) AS TotalOrders
FROM [Order] O
WHERE O.status IN ('Paid','Shipped','Delivered')
GROUP BY FORMAT(O.orderDate,'yyyy-MM');
GO

-- 3. vw_ProductRanking (Xếp hạng sản phẩm theo lượt xem, mua và đánh giá)
CREATE VIEW vw_ProductRanking AS
SELECT
    P.productId,
    P.name,
    COUNT(DISTINCT UB.behaviorId) AS views,
    COUNT(DISTINCT OD.orderDetailId) AS purchases,
    AVG(CAST(R.rating AS FLOAT)) AS averageRating
FROM Product P
LEFT JOIN UserBehavior UB ON UB.productId = P.productId AND UB.actionType = 'View'
LEFT JOIN OrderDetail OD ON OD.productId = P.productId
LEFT JOIN Review R ON R.productId = P.productId
GROUP BY P.productId, P.name;
GO

-- 4. vw_CustomerLoyaltySummary (Tổng hợp thông tin khách hàng thân thiết)
CREATE VIEW vw_CustomerLoyaltySummary AS
SELECT
    A.accountId,
    UP.name AS CustomerName,
    ISNULL(LP.points, 0) AS TotalPoints,
    ISNULL(LT.name, N'Thành viên') AS CurrentTier,
    ISNULL(LT.discountRate, 0.0) AS TierDiscount
FROM Account A
JOIN UserProfile UP ON A.accountId = UP.accountId
LEFT JOIN LoyaltyPoint LP ON A.accountId = LP.accountId
LEFT JOIN Account_Tier AT ON A.accountId = AT.accountId
LEFT JOIN LoyaltyTier LT ON AT.tierId = LT.tierId
WHERE A.role = 'Customer';
GO

---
--## Stored Procedures
---
-- 1. RecommendProductsForUser (Đề xuất sản phẩm theo khảo sát)
IF OBJECT_ID('RecommendProductsForUser', 'P') IS NOT NULL
    DROP PROCEDURE RecommendProductsForUser;
GO
CREATE PROCEDURE RecommendProductsForUser
    @accountId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP 10 P.productId, P.name, P.price, PA.productType, PA.suitableSkinType, PA.targetConcern
    FROM CustomerSurvey CS
    JOIN ProductAttributes PA ON (CS.skinType = PA.suitableSkinType OR CS.concerns LIKE '%' + PA.targetConcern + '%')
    JOIN Product P ON P.productId = PA.productId
    WHERE CS.accountId = @accountId AND P.status = 'Available'
    ORDER BY P.price;
END;
GO

-- 2. sp_AddNewAdmin (Quản trị: Thêm Admin mới an toàn)
IF OBJECT_ID('sp_AddNewAdmin', 'P') IS NOT NULL
    DROP PROCEDURE sp_AddNewAdmin;
GO
CREATE PROCEDURE sp_AddNewAdmin
    @creatorUsername NVARCHAR(50),      
    @newUsername NVARCHAR(50),
    @password NVARCHAR(255),
    @email NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM Account WHERE username = @creatorUsername AND role = 'Admin')
    BEGIN
        RAISERROR (N'❌ Bạn không có quyền thêm Admin mới.', 16, 1);
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM Account WHERE username = @newUsername OR email = @email)
    BEGIN
        RAISERROR (N'⚠️ Tài khoản hoặc email đã tồn tại, vui lòng chọn khác.', 16, 1);
        RETURN;
    END

    INSERT INTO Account (username, password, email, role, status)
    VALUES (@newUsername, @password, @email, N'Admin', N'Active');

    DECLARE @newAccountId INT = SCOPE_IDENTITY();

    UPDATE UserProfile
    SET name = N'Quản trị viên mới', phone = N'0901111222', address = N'Văn phòng trung tâm'
    WHERE accountId = @newAccountId;

    PRINT N'Admin mới đã được thêm thành công.';
END;
GO

-- 3. sp_ProcessOrderFulfillment (Tác vụ phức tạp khi hoàn tất đơn hàng)
IF OBJECT_ID('sp_ProcessOrderFulfillment', 'P') IS NOT NULL
    DROP PROCEDURE sp_ProcessOrderFulfillment;
GO
CREATE PROCEDURE sp_ProcessOrderFulfillment
    @orderId INT,
    @staffId INT
AS
BEGIN
    SET NOCOUNT ON;
    
    BEGIN TRY
        BEGIN TRANSACTION;

        -- 1. Cập nhật trạng thái đơn hàng (Trigger Loyalty sẽ chạy)
        UPDATE [Order] 
        SET status = 'Delivered', paymentStatus = 'Paid' 
        WHERE orderId = @orderId AND status <> 'Delivered';

        -- 2. Cập nhật lô hàng (Trigger ShippingHistory sẽ chạy)
        UPDATE Shipment
        SET status = N'Đã giao', actualDeliveryDate = GETDATE()
        WHERE orderId = @orderId;

        -- 3. Ghi log hành động
        INSERT INTO TransactionLog (action, tableName, recordId, accountId, actionTime)
        VALUES (N'Đánh dấu đơn hàng hoàn tất', N'Order', @orderId, @staffId, GETDATE());

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH
END
GO

---
-- Dữ liệu mẫu hoàn chỉnh và an toàn
---
-- Bước 1: Chèn dữ liệu cơ bản
INSERT INTO Account (username, password, email, role, status)
VALUES
('admin', '123456', 'admin@mypham.vn', 'Admin', 'Active'),
('staff1', '123456', 'staff1@mypham.vn', 'Staff', 'Active'),
('shipper1', '123456', 'ship1@mypham.vn', 'Shipper', 'Active'),
('shipper2', '123456', 'ship2@mypham.vn', 'Shipper', 'Active');
GO

-- Chèn các tài khoản khách hàng và thông tin cá nhân
-- Khắc phục lỗi: Sử dụng biến bảng và chỉ chèn các tài khoản một lần duy nhất
DECLARE @customer_table TABLE (username NVARCHAR(50), name NVARCHAR(150), email NVARCHAR(100), phone NVARCHAR(20), address NVARCHAR(255), birthDate DATE);

-- Thêm 5 tài khoản khách hàng cố định
INSERT INTO @customer_table (username, name, email, phone, address, birthDate) VALUES
('user1', N'Nguyễn Minh Anh', 'u1@mail.vn', '0905123123', N'123 Nguyễn Trãi, Hà Nội', DATEADD(YEAR, -25, GETDATE())),
('user2', N'Lê Thảo Nhi', 'u2@mail.vn', '0909789456', N'56 Hai Bà Trưng, TP.HCM', DATEADD(YEAR, -22, GETDATE())),
('user3', N'Trần Quốc Huy', 'u3@mail.vn', '0912334455', N'12 Lê Duẩn, Đà Nẵng', DATEADD(YEAR, -28, GETDATE())),
('user4', N'Phạm Hồng Hà', 'u4@mail.vn', '0907666444', N'98 Nguyễn Văn Cừ, Cần Thơ', DATEADD(YEAR, -30, GETDATE())),
('user5', N'Võ Hữu Tài', 'u5@mail.vn', '0908333444', N'77 Bùi Thị Xuân, Huế', DATEADD(YEAR, -24, GETDATE()));

-- Chèn 50 tài khoản khách hàng ngẫu nhiên khác
DECLARE @i INT = 1;
WHILE @i <= 50
BEGIN
    DECLARE @ho NVARCHAR(50) = (SELECT TOP 1 value FROM STRING_SPLIT(N'Nguyễn,Trần,Lê,Phạm,Đặng,Hồ,Bùi,Võ,Đỗ,Huỳnh,Trịnh,Cao,Tô,Lâm,Ngô,Phan,Đường,Lý,Kiều,Mai,Hoàng,Châu,Quách,Tạ,Triệu,Hà,Đinh,Khương,Lương,Giang,Trọng,Thanh,Thảo,Minh', ',') ORDER BY NEWID());
    DECLARE @ten NVARCHAR(50) = (SELECT TOP 1 value FROM STRING_SPLIT(N'Văn An,Quốc Anh,Minh Tuấn,Hữu Phúc,Ngọc Duy,Đức Thịnh,Gia Huy,Trung Kiên,Quang Vinh,Thanh Tùng,Thảo Linh,Ngọc Minh,Mỹ Duyên,Thanh Trúc,Bảo Ngọc,Diễm My,Khánh Linh,Thu Hà,Phương Anh,Cẩm Tú', ',') ORDER BY NEWID());
    DECLARE @name NVARCHAR(150) = @ho + N' ' + @ten;
    DECLARE @username NVARCHAR(50) = 'customer' + FORMAT(@i,'00');
    DECLARE @email NVARCHAR(100) = @username + '@uef.com';
    DECLARE @phone NVARCHAR(20) = '090' + RIGHT('000000' + CAST(1000+@i AS NVARCHAR), 6);
    DECLARE @address NVARCHAR(255) = (SELECT TOP 1 value FROM STRING_SPLIT(N'Quận 1,Quận 3,Quận 4,Quận 5,Quận 6,Quận 7,Quận 8,Quận 10,Quận 11,Quận 12,Bình Thạnh,Tân Bình,Tân Phú,Gò Vấp,Phú Nhuận,Thủ Đức,Bình Tân,Nhà Bè,Hóc Môn,Củ Chi', ',') ORDER BY NEWID());
    DECLARE @birthYear INT = 1980 + (ABS(CHECKSUM(NEWID())) % 25);
    
    INSERT INTO @customer_table (username, name, email, phone, address, birthDate)
    VALUES (@username, @name, @email, @phone, @address, DATEADD(YEAR, -20, GETDATE()));
    
    SET @i += 1;
END;

-- CHÈN DỮ LIỆU VÀO BẢNG CHÍNH TỪ BIẾN BẢNG
-- Đảm bảo không có ID nào bị trùng lặp
INSERT INTO Account (username, password, email, role, status)
SELECT username, '123456', email, 'Customer', 'Active' FROM @customer_table;
GO

-- Chèn dữ liệu cho các bảng còn lại
-- 10.3 ShipperProfile
INSERT INTO ShipperProfile (accountId, name, phone, vehicleInfo, currentLocation)
VALUES ((SELECT accountId FROM Account WHERE username='shipper1'), N'Nguyễn Văn Shipper', '0911222333', N'Xe máy Honda Wave', N'Hà Nội'), ((SELECT accountId FROM Account WHERE username='shipper2'), N'Lê Thị Giao', '0922333444', N'Xe tay ga', N'TP.HCM');
GO

-- 10.4 Danh mục & Brands
INSERT INTO Category (name, description) VALUES (N'Sữa rửa mặt', N'Làm sạch da, loại bỏ bụi bẩn và bã nhờn'), (N'Serum', N'Dưỡng da chuyên sâu'), (N'Kem dưỡng', N'Dưỡng ẩm và phục hồi da'), (N'Toner', N'Cân bằng da sau rửa mặt'), (N'Mặt nạ', N'Cung cấp dưỡng chất tức thì'), (N'Kem chống nắng', N'Bảo vệ da khỏi tia UV'), (N'Tẩy trang', N'Làm sạch lớp trang điểm'), (N'Son môi', N'Làm đẹp và dưỡng môi'), (N'Thực phẩm chức năng', N'Hỗ trợ chăm sóc da từ bên trong'), (N'Nước hoa', N'Tạo hương thơm quyến rũ');
GO

INSERT INTO Brand (brandName, country, description, logoUrl)
VALUES (N'Caryophy', N'Hàn Quốc', N'Dòng mỹ phẩm thiên nhiên nổi tiếng', '/images/brands/caryophy.png'), (N'Innisfree', N'Hàn Quốc', N'Sản phẩm từ đảo Jeju', '/images/brands/innisfree.png'), (N'L''Oreal', N'Pháp', N'Thương hiệu mỹ phẩm toàn cầu', '/images/brands/loreal.png'), (N'Some By Mi', N'Hàn Quốc', N'Chuyên về sản phẩm trị mụn', '/images/brands/somebymi.png'), (N'The Ordinary', 'Canada', N'Thành phần tinh khiết, an toàn', '/images/brands/theordinary.png'), (N'Hada Labo', N'Nhật Bản', N'Dưỡng ẩm sâu và phục hồi da', '/images/brands/hadalabo.png'), (N'La Roche-Posay', N'Pháp', N'Dành cho da nhạy cảm', '/images/brands/larocheposay.png'), (N'Vichy', N'Pháp', N'Chăm sóc da chuyên nghiệp', '/images/brands/vichy.png'), (N'Cocoon', N'Việt Nam', N'Thuần chay và tự nhiên', '/images/brands/cocoon.png'), (N'MAC', N'Mỹ', N'Mỹ phẩm trang điểm chuyên nghiệp', '/images/brands/mac.png');
GO

-- 10.5 Discount codes
INSERT INTO DiscountCode (code, description, discountPercent, startDate, endDate, status)
VALUES ('GIAOSIEUNHANH', N'Giảm 10% cho đơn hàng từ 300k', 10, '2025-10-01', '2025-12-31', N'Hoạt động'), ('CHAMSOCDA', N'Giảm 15% sản phẩm dưỡng da', 15, '2025-10-05', '2025-11-30', N'Hoạt động'), ('KHAITRUONG', N'Giảm 20% cho khách hàng mới', 20, '2025-09-01', '2025-12-01', N'Hoạt động');
GO

-- 10.7 Sản phẩm (100 Products)
DECLARE @j INT = 1;
WHILE @j <= 100
BEGIN
    DECLARE @brandName NVARCHAR(100) = (SELECT TOP 1 brandName FROM Brand ORDER BY NEWID());
    DECLARE @productType NVARCHAR(100) = (SELECT TOP 1 value FROM STRING_SPLIT(N'Serum,Sữa rửa mặt,Toner,Son,Kem chống nắng,Mask,Tẩy trang,Dưỡng ẩm,Trẻ hóa', ',') ORDER BY NEWID());
    DECLARE @skinType NVARCHAR(50) = (SELECT TOP 1 value FROM STRING_SPLIT(N'Da dầu,Da khô,Da hỗn hợp,Da nhạy cảm,Da thường', ',') ORDER BY NEWID());
    DECLARE @concern NVARCHAR(100) = (SELECT TOP 1 value FROM STRING_SPLIT(N'Mụn,Nám,Lão hóa,Dưỡng ẩm,Thâm sạm,Lỗ chân lông,Chống nắng,Trắng da', ',') ORDER BY NEWID());
    DECLARE @name NVARCHAR(200) = N'Sản phẩm ' + CAST(@j AS NVARCHAR) + N' - ' + @brandName + N' ' + @productType;
    DECLARE @desc NVARCHAR(MAX) = N'Sản phẩm dành cho ' + @skinType + N', giúp ' + LOWER(@concern);
    DECLARE @price DECIMAL(12,2) = 90000 + (@j * 1500);
    DECLARE @stock INT = 30 + (@j % 120);
    DECLARE @catId INT = ((@j-1) % 10) + 1;
    DECLARE @brandId INT = (SELECT TOP 1 brandId FROM Brand WHERE brandName = @brandName);
    DECLARE @img NVARCHAR(255) = '/images/products/product-' + CAST(@j AS NVARCHAR) + '/main.jpg';

    INSERT INTO Product (name, description, price, stock, imageUrl, status, categoryId, brandId, costPrice) 
    VALUES (@name, @desc, @price, @stock, @img, N'Available', @catId, @brandId, @price * 0.7); 
    
    DECLARE @pid INT = SCOPE_IDENTITY();

    INSERT INTO ProductAttributes (productId, suitableSkinType, targetConcern, productType, expiryDate)
    VALUES (@pid, @skinType, @concern, @productType, DATEADD(YEAR,2,GETDATE()));

    INSERT INTO ProductImage (productId, imageUrl, isPrimary) VALUES
    (@pid, @img, 1), (@pid, '/images/products/product-' + CAST(@j AS NVARCHAR) + '/1.jpg', 0), (@pid, '/images/products/product-' + CAST(@j AS NVARCHAR) + '/2.jpg', 0);

    INSERT INTO ProductRanking (productId, views, purchases, averageRating)
    VALUES (@pid, 0, 0, 0);

    SET @j += 1;
END;
GO

-- 10.8 Blog, BlogCategory
INSERT INTO BlogCategory (name, description) VALUES (N'Làm đẹp', N'Tips, xu hướng và hướng dẫn làm đẹp'), (N'Dưỡng da', N'Tin tức, review và sản phẩm chăm sóc da'), (N'Make-up', N'Hướng dẫn trang điểm và sản phẩm make-up'), (N'Xu hướng', N'Tin tức về các xu hướng mới'), (N'Mẹo chăm sóc sức khỏe', N'Lời khuyên về sức khỏe và dinh dưỡng');
GO

-- Chèn Blog
DECLARE @adminId INT = (SELECT accountId FROM Account WHERE role='Admin');
DECLARE @staffId INT = (SELECT accountId FROM Account WHERE username='staff1');
INSERT INTO Blog (authorId, title, content)
VALUES (@adminId, 'Tiêu đề blog 1', 'Nội dung blog 1');

DECLARE @blogId INT = SCOPE_IDENTITY();
INSERT INTO Blog_BlogCategory (blogId, blogCategoryId) VALUES (@blogId, 1),(@blogId, 2);

INSERT INTO Blog (authorId, title, content)
VALUES (@staffId, 'Bài viết cần duyệt', 'Nội dung bài viết mới');
GO

-- 10.9 Nhà cung cấp (Supplier)
INSERT INTO Supplier (supplierName, contactName, phone, email, address)
VALUES (N'Công ty TNHH Mỹ Phẩm Hàn Việt', N'Lê Thị Mai', '0905123456', 'contact@hanviet.vn', N'123 Nguyễn Trãi, Hà Nội'), (N'Công ty TNHH Thiên Nhiên Xanh', N'Nguyễn Văn Lộc', '0902345678', 'info@thiennhienxanh.vn', N'45 Điện Biên Phủ, TP.HCM'), (N'Công ty CP Dược Mỹ Phẩm Sakura', N'Trần Minh Hằng', '0912345789', 'support@sakura.vn', N'99 Lý Thường Kiệt, Đà Nẵng'), (N'Công ty TNHH Shiseido Việt Nam', N'Phạm Hồng Anh', '0908789456', 'admin@shiseido.vn', N'28 Nguyễn Huệ, TP.HCM'), (N'Công ty TNHH Caryophy', N'Nguyễn Thảo', '0903334445', 'sales@caryophy.vn', N'85 Pasteur, Hà Nội');
GO

-- 10.10 Kho hàng (Warehouse)
INSERT INTO Warehouse (warehouseName, location, capacity)
VALUES (N'Kho Trung Tâm Hà Nội', N'123 Nguyễn Văn Cừ, Hà Nội', 10000), (N'Kho TP.HCM', N'45 Nguyễn Hữu Cảnh, TP.HCM', 8000), (N'Kho Đà Nẵng', N'25 Nguyễn Tri Phương, Đà Nẵng', 5000);
GO

-- 10.11 Nhập kho (ImportReceipt + ImportDetail)
INSERT INTO ImportReceipt (supplierId, staffId, totalAmount, note)
VALUES (1, (SELECT accountId FROM Account WHERE role='Admin'), 12000000, N'Nhập lô hàng tháng 1'), (2, (SELECT accountId FROM Account WHERE role='Admin'), 9000000, N'Bổ sung sản phẩm mới'), (3, (SELECT accountId FROM Account WHERE role='Admin'), 15000000, N'Hàng dưỡng da cao cấp'), (4, (SELECT accountId FROM Account WHERE role='Admin'), 11000000, N'Sản phẩm chăm sóc tóc'), (5, (SELECT accountId FROM Account WHERE role='Admin'), 13000000, N'Serum và kem dưỡng Caryophy');
GO

INSERT INTO ImportReceiptDetail (importId, productId, quantity, unitCost)
VALUES (1, 1, 100, 120000), (1, 2, 80, 135000), (2, 3, 60, 98000), (2, 4, 120, 150000), (3, 5, 100, 210000), (4, 6, 70, 180000), (4, 7, 90, 250000), (5, 8, 60, 275000), (5, 9, 80, 320000), (5, 10, 50, 400000);
GO

-- 10.12 Đơn hàng (Order) + Chi tiết (OrderDetail) + Thanh toán (Payment)
DECLARE @ord INT = 1;
WHILE @ord <= 50
BEGIN
    DECLARE @accountId INT = (SELECT TOP 1 accountId FROM Account WHERE role='Customer' ORDER BY NEWID());
    DECLARE @shipperId INT = (SELECT TOP 1 shipperId FROM ShipperProfile ORDER BY NEWID());
    DECLARE @address NVARCHAR(255) = (SELECT TOP 1 address FROM UserProfile WHERE accountId=@accountId);
    IF @address IS NULL SET @address = N'Địa chỉ giao hàng mặc định';
    DECLARE @status NVARCHAR(20) = (SELECT TOP 1 value FROM STRING_SPLIT(N'Pending,Paid,Shipped,Delivered,Cancelled', ',') ORDER BY NEWID());
    DECLARE @orderDate DATETIME = DATEADD(DAY, -ABS(CHECKSUM(NEWID())) % 180, GETDATE());

    INSERT INTO [Order] (accountId, orderDate, status, totalAmount, shippingAddress, discountCodeId, assignedShipperId)
    VALUES (@accountId, @orderDate, @status, 0, @address, (SELECT TOP 1 discountCodeId FROM DiscountCode ORDER BY NEWID()), @shipperId);

    DECLARE @orderId INT = SCOPE_IDENTITY();
    DECLARE @itemCount INT = 1 + ABS(CHECKSUM(NEWID())) % 3;
    DECLARE @total DECIMAL(12,2) = 0;

    WHILE @itemCount > 0
    BEGIN
        DECLARE @productId INT = (SELECT TOP 1 productId FROM Product WHERE stock > 10 ORDER BY NEWID());
        IF @productId IS NULL BREAK;

        DECLARE @quantity INT = 1 + ABS(CHECKSUM(NEWID())) % 2;
        DECLARE @price DECIMAL(12,2) = (SELECT price FROM Product WHERE productId=@productId);

        INSERT INTO OrderDetail (orderId, productId, quantity, unitPrice)
        VALUES (@orderId, @productId, @quantity, @price);

        SET @total += @price * @quantity;
        SET @itemCount -= 1;
    END;

    UPDATE [Order] SET totalAmount=@total WHERE orderId=@orderId;

    IF @status IN ('Paid','Shipped','Delivered')
        INSERT INTO Payment (orderId, paymentMethod, paymentDate, status)
        VALUES (@orderId, N'CreditCard', @orderDate, N'Success');
    ELSE IF @status='Cancelled'
        INSERT INTO Payment (orderId, paymentMethod, paymentDate, status)
        VALUES (@orderId, N'CreditCard', @orderDate, N'Failed');

    SET @ord += 1;
END;
GO

-- 10.13 Vận chuyển (ShippingCompany + Shipment)
INSERT INTO ShippingCompany (companyName, hotline, feePerKm, website)
VALUES (N'Giao Hàng Nhanh', '19001234', 3500, 'https://ghn.vn'), (N'Giao Hàng Tiết Kiệm', '19006368', 3000, 'https://ghtk.vn'), (N'Viettel Post', '19008095', 4000, 'https://viettelpost.vn');
GO

-- SHIPMENT - KHẮC PHỤC LỖI: CHỈ DÙNG OFFSET/FETCH
INSERT INTO Shipment (orderId, shippingCompanyId, trackingCode, status)
VALUES
(
    (SELECT orderId FROM [Order] WHERE status = 'Shipped' ORDER BY orderId ASC OFFSET 0 ROWS FETCH NEXT 1 ROWS ONLY), 1, 'GHN12345', N'Đang giao'
),
(
    (SELECT orderId FROM [Order] WHERE status = 'Shipped' ORDER BY orderId ASC OFFSET 1 ROWS FETCH NEXT 1 ROWS ONLY), 2, 'GHTK98765', N'Đã giao'
),
(
    (SELECT orderId FROM [Order] WHERE status = 'Shipped' ORDER BY orderId ASC OFFSET 2 ROWS FETCH NEXT 1 ROWS ONLY), 3, 'VT123456', N'Đã giao'
),
(
    (SELECT orderId FROM [Order] WHERE status = 'Shipped' ORDER BY orderId ASC OFFSET 3 ROWS FETCH NEXT 1 ROWS ONLY), 1, 'GHN77889', N'Hoàn hàng'
);
GO

-- RETURN REQUEST - KHẮC PHỤC LỖI: CHỈ DÙNG OFFSET/FETCH
INSERT INTO ReturnRequest (orderId, accountId, reason, status)
VALUES
(
    (SELECT orderId FROM [Order] WHERE status = 'Delivered' ORDER BY orderId ASC OFFSET 0 ROWS FETCH NEXT 1 ROWS ONLY),
    (SELECT accountId FROM [Order] WHERE status = 'Delivered' ORDER BY orderId ASC OFFSET 0 ROWS FETCH NEXT 1 ROWS ONLY),
    N'Sản phẩm bị hư hộp', 
    N'Chờ duyệt'
),
(
    (SELECT orderId FROM [Order] WHERE status = 'Delivered' ORDER BY orderId ASC OFFSET 1 ROWS FETCH NEXT 1 ROWS ONLY),
    (SELECT accountId FROM [Order] WHERE status = 'Delivered' ORDER BY orderId ASC OFFSET 1 ROWS FETCH NEXT 1 ROWS ONLY),
    N'Giao sai màu sản phẩm', 
    N'Đã duyệt'
);
GO

-- INVOICE (Chèn 4 Invoice cho 4 Order đầu tiên)
INSERT INTO Invoice (orderId, totalAmount)
SELECT TOP 4
    orderId,
    totalAmount
FROM [Order]
ORDER BY orderId ASC; 
GO

-- VOUCHER USAGE HISTORY (Chèn 3 lần sử dụng Voucher đầu tiên có Discount Code)
INSERT INTO VoucherUsageHistory (accountId, discountCodeId, orderId)
SELECT TOP 3
    accountId,
    discountCodeId,
    orderId
FROM [Order]
WHERE discountCodeId IS NOT NULL 
ORDER BY orderId ASC;
GO

-- 10.14 Reviews, UserBehavior (Dữ liệu ngẫu nhiên)
DECLARE @r INT = 1;
WHILE @r <= 300
BEGIN
    INSERT INTO Review (accountId, productId, rating, comment)
    VALUES (
        (SELECT TOP 1 accountId FROM Account WHERE role='Customer' ORDER BY NEWID()),
        (SELECT TOP 1 productId FROM Product ORDER BY NEWID()), 3 + ABS(CHECKSUM(NEWID())) % 3,
        (SELECT TOP 1 value FROM STRING_SPLIT(N'Rất tốt,Hiệu quả rõ rệt,Da mình cải thiện,Giao hàng nhanh,Đóng gói đẹp,Giá hợp lý,Phù hợp da nhạy cảm,Không kích ứng,Rất hài lòng', ',') ORDER BY NEWID())
    );

    INSERT INTO UserBehavior (accountId, productId, actionType)
    VALUES (
        (SELECT TOP 1 accountId FROM Account WHERE role='Customer' ORDER BY NEWID()),
        (SELECT TOP 1 productId FROM Product ORDER BY NEWID()),
        (SELECT TOP 1 value FROM STRING_SPLIT(N'View,AddToCart,Purchase,Review', ',') ORDER BY NEWID())
    );

    SET @r += 1;
END;
GO

-- 10.15 Cập nhật ProductRanking views/rating
UPDATE PR
SET PR.views = ISNULL(UB.cnt, 0), PR.averageRating = ISNULL(R.avg_rating, 0)
FROM ProductRanking PR
LEFT JOIN (SELECT productId, COUNT(*) AS cnt FROM UserBehavior WHERE actionType = 'View' GROUP BY productId) UB ON PR.productId = UB.productId
LEFT JOIN (SELECT productId, AVG(CAST(rating AS FLOAT)) AS avg_rating FROM Review GROUP BY productId) R ON PR.productId = R.productId;
GO

--
-- Dữ liệu mẫu cho các bảng mới
--

-- 1. LoyaltyTier
INSERT INTO LoyaltyTier (name, minPoints, discountRate, upgradeCriteria)
VALUES
(N'Thành viên', 0, 0.0, N'Mới đăng ký'),
(N'Bạc', 500, 0.05, N'Đạt 500 điểm'),
(N'Vàng', 1500, 0.10, N'Đạt 1500 điểm'),
(N'Kim Cương', 5000, 0.15, N'Đạt 5000 điểm');
GO

-- 2. NotificationPreference (Cho 10 khách hàng đầu tiên)
-- KHẮC PHỤC LỖI: Dùng TOP 10 để lấy 10 khách hàng bất kỳ, tránh lỗi nếu số lượng khách hàng thay đổi
INSERT INTO NotificationPreference (accountId, emailMarketing, smsUpdates, orderAlerts)
SELECT TOP 10 accountId, 1, 0, 1
FROM Account
WHERE role = 'Customer'
ORDER BY NEWID();
GO

-- 3. Account_Tier (Gán cấp bậc Bạc cho 5 khách hàng có điểm mẫu)
-- KHẮC PHỤC LỖI: Chèn dữ liệu LoyaltyPoint trước
INSERT INTO LoyaltyPoint (accountId, points) 
SELECT
    A.accountId, 
    CASE A.username
        WHEN 'user1' THEN 120
        WHEN 'user2' THEN 80
        WHEN 'user3' THEN 150
        WHEN 'user4' THEN 200
        WHEN 'user5' THEN 60
        ELSE 0
    END
FROM Account A
WHERE A.username IN ('user1', 'user2', 'user3', 'user4', 'user5');
GO
-- Sau khi có điểm, trigger trg_UpdateLoyaltyTier_OnPointsUpdate sẽ tự động cập nhật Account_Tier

-- 4. Wishlist & WishlistItem (Tạo Wishlist cho 5 khách hàng)
-- KHẮC PHỤC LỖI: SỬ DỤNG TOP 5 VÀ NOT IN ĐỂ TRÁNH TRÙNG LẶP
DECLARE @top5customer TABLE (accountId INT);
INSERT INTO @top5customer SELECT TOP 5 accountId FROM Account WHERE role = 'Customer' AND NOT EXISTS (SELECT 1 FROM Wishlist WHERE Wishlist.accountId = Account.accountId) ORDER BY NEWID();

INSERT INTO Wishlist (accountId)
SELECT accountId FROM @top5customer;

DECLARE @wishlistId INT;
DECLARE cur_wishlist CURSOR FOR SELECT wishlistId FROM Wishlist WHERE accountId IN (SELECT accountId FROM @top5customer);
OPEN cur_wishlist;
FETCH NEXT FROM cur_wishlist INTO @wishlistId;

WHILE @@FETCH_STATUS = 0
BEGIN
    INSERT INTO WishlistItem (wishlistId, productId)
    SELECT @wishlistId, productId FROM Product ORDER BY NEWID() OFFSET 0 ROWS FETCH NEXT 3 ROWS ONLY;
    FETCH NEXT FROM cur_wishlist INTO @wishlistId;
END;
CLOSE cur_wishlist;
DEALLOCATE cur_wishlist;
GO

-- 5. CostOfGoodsSoldLog (Ghi log COGS cho 5 chi tiết đơn hàng đầu tiên)
INSERT INTO CostOfGoodsSoldLog (productId, orderDetailId, unitCost, quantity, sourceType)
SELECT TOP 5
    OD.productId,
    OD.orderDetailId,
    P.costPrice,
    OD.quantity,
    N'Sale'
FROM OrderDetail OD
JOIN Product P ON OD.productId = P.productId
ORDER BY OD.orderDetailId ASC;
GO

-- Lookbook (Bộ sưu tập)
INSERT INTO Lookbook (lookbookName, description, imageUrl, createdBy)
SELECT TOP 3 N'Lookbook ' + CAST(ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS NVARCHAR), N'Mô tả nội dung xu hướng làm đẹp, combo gợi ý ' + CAST(ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS NVARCHAR), '/images/lookbook/look-' + CAST(ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS NVARCHAR) + '.png', (SELECT TOP 1 accountId FROM Account WHERE role = 'Admin') FROM sys.objects;
GO

-- LookbookProduct (Chi tiết Lookbook)
DECLARE @lk INT = 1;
WHILE @lk <= 3
BEGIN
    INSERT INTO LookbookProduct (lookbookId, productId)
    SELECT @lk, productId FROM (SELECT productId, ROW_NUMBER() OVER (ORDER BY NEWID()) AS rn FROM Product) t WHERE rn BETWEEN 1 AND 4;
    SET @lk = @lk + 1;
END
GO

-- LoyaltyPoint & Referral, Feedback
-- KHẮC PHỤC LỖI: SỬ DỤNG OFFSET/FETCH ĐỂ LẤY CÁC TÀI KHOẢN KHÁCH HÀNG TƯƠNG ỨNG
DECLARE @referrer1 INT = (SELECT accountId FROM Account WHERE role = 'Customer' ORDER BY accountId ASC OFFSET 5 ROWS FETCH NEXT 1 ROWS ONLY);
DECLARE @referred1 INT = (SELECT accountId FROM Account WHERE role = 'Customer' ORDER BY accountId ASC OFFSET 6 ROWS FETCH NEXT 1 ROWS ONLY);
DECLARE @referrer2 INT = (SELECT accountId FROM Account WHERE role = 'Customer' ORDER BY accountId ASC OFFSET 7 ROWS FETCH NEXT 1 ROWS ONLY);
DECLARE @referred2 INT = (SELECT accountId FROM Account WHERE role = 'Customer' ORDER BY accountId ASC OFFSET 8 ROWS FETCH NEXT 1 ROWS ONLY);
DECLARE @referrer3 INT = (SELECT accountId FROM Account WHERE role = 'Customer' ORDER BY accountId ASC OFFSET 9 ROWS FETCH NEXT 1 ROWS ONLY);
DECLARE @referred3 INT = (SELECT accountId FROM Account WHERE role = 'Customer' ORDER BY accountId ASC OFFSET 10 ROWS FETCH NEXT 1 ROWS ONLY);

INSERT INTO Referral (referrerId, referredId, rewardPoints) VALUES
(@referrer1, @referred1, 50),
(@referrer2, @referred2, 50),
(@referrer3, @referred3, 50);
GO

INSERT INTO Feedback (accountId, rating, content) 
VALUES
((SELECT accountId FROM Account WHERE username='user1'), 5, N'Sản phẩm tốt, giao hàng nhanh!'),
((SELECT accountId FROM Account WHERE username='user2'), 4, N'Đóng gói cẩn thận, nhân viên nhiệt tình.'),
((SELECT accountId FROM Account WHERE username='user3'), 5, N'Mình rất hài lòng, sẽ ủng hộ tiếp!'),
((SELECT accountId FROM Account WHERE username='user4'), 3, N'Sản phẩm tạm ổn nhưng giao hơi lâu.');
GO

-- Blog - BlogCategory (Bổ sung các liên kết còn lại an toàn)
DECLARE @lastBlogId INT = (SELECT MAX(blogId) FROM Blog);
INSERT INTO Blog_BlogCategory (blogId, blogCategoryId) SELECT @lastBlogId, BC.blogCategoryId FROM BlogCategory BC WHERE BC.blogCategoryId IN (3, 4, 5) AND NOT EXISTS (SELECT 1 FROM Blog_BlogCategory BBC WHERE BBC.blogId = @lastBlogId AND BBC.blogCategoryId = BC.blogCategoryId);
GO

-- SUPPORT TICKET & CHAT MESSAGE
INSERT INTO SupportTicket (accountId, staffId, subject, description, status)
VALUES ((SELECT accountId FROM Account WHERE username='user1'), (SELECT accountId FROM Account WHERE username='staff1'), N'Vấn đề giao hàng', N'Tôi nhận sai sản phẩm', N'Đang xử lý'),
       ((SELECT accountId FROM Account WHERE username='user2'), (SELECT accountId FROM Account WHERE username='staff1'), N'Tư vấn chăm sóc da', N'Mong được tư vấn sản phẩm phù hợp da khô', N'Mới'),
       ((SELECT accountId FROM Account WHERE username='user3'), (SELECT accountId FROM Account WHERE username='staff1'), N'Khiếu nại thanh toán', N'Tôi bị trừ tiền 2 lần', N'Đang xử lý'),
       ((SELECT accountId FROM Account WHERE username='user4'), (SELECT accountId FROM Account WHERE username='staff1'), N'Hỏi về khuyến mãi', N'Code giảm giá không dùng được', N'Hoàn tất');
GO

INSERT INTO ChatMessage (ticketId, senderId, receiverId, message)
VALUES ((SELECT ticketId FROM SupportTicket WHERE accountId = (SELECT accountId FROM Account WHERE username='user1')), (SELECT accountId FROM Account WHERE username='user1'), (SELECT accountId FROM Account WHERE username='staff1'), N'Anh/chị ơi tôi nhận sai hàng rồi ạ'),
       ((SELECT ticketId FROM SupportTicket WHERE accountId = (SELECT accountId FROM Account WHERE username='user1')), (SELECT accountId FROM Account WHERE username='staff1'), (SELECT accountId FROM Account WHERE username='user1'), N'Dạ em xin lỗi, bên em sẽ đổi lại sản phẩm trong hôm nay nhé'),
       ((SELECT ticketId FROM SupportTicket WHERE accountId = (SELECT accountId FROM Account WHERE Account.username='user2')), (SELECT accountId FROM Account WHERE Account.username='user2'), (SELECT accountId FROM Account WHERE Account.username='staff1'), N'Cho em hỏi da khô nên dùng loại nào ạ?'),
       ((SELECT ticketId FROM SupportTicket WHERE accountId = (SELECT accountId FROM Account WHERE Account.username='user2')), (SELECT accountId FROM Account WHERE Account.username='staff1'), (SELECT accountId FROM Account WHERE Account.username='user2'), N'Bạn nên dùng dòng Caryophy hoặc Hada Labo dưỡng ẩm ạ');
GO

-----------------------------------------------------
-- CẬP NHẬT HÌNH ẢNH --------------------------------
-----------------------------------------------------
UPDATE Product
SET 
    imageUrl = 'https://product.hstatic.net/200000551679/product/zoom-extra2-212925_4443c62cb8aa4f7fbb794f60ec51325a.png', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 1;

UPDATE Product
SET 
    imageUrl = 'https://media.hasaki.vn/hsk/vichy-aqualia.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 2;

UPDATE Product
SET 
    imageUrl = 'https://product.hstatic.net/200000150709/product/kem-duong-am-dang-gel-innisfree-jeju-cherry-blossom-jelly-cream-1-1_af782b073e2d42a18ffa1d1bfc24dbab.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 3;

UPDATE Product
SET 
    imageUrl = 'https://bizweb.dktcdn.net/100/345/186/products/59919929-2690680757671515-6198263344344858624-o.jpg?v=1621224029657', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 4;

UPDATE Product
SET 
    imageUrl = 'https://down-vn.img.susercontent.com/file/vn-11134207-7ra0g-m7hbkexbbcj760.webp', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 5;

UPDATE Product
SET 
    imageUrl = 'https://bizweb.dktcdn.net/thumb/1024x1024/100/443/867/products/nuoc-tay-trang-la-roche-posay-peaux-reactives-cho-da-nhay-cam-400ml.png?v=1715500346907', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 6;

UPDATE Product
SET 
    imageUrl = 'https://media.hcdn.vn/wysiwyg/nhphuong/nhp/gel-duong-am-giu-nuoc-vichy-cho-da-thuong-da-kho-50ml.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 7;

UPDATE Product
SET 
    imageUrl = 'https://media.hcdn.vn/catalog/product/c/o/combo-l-oreal-cham-soc-da-hang-ngay-3-mon-1-1742971664_img_450x450_31d6f9_fit_center.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 8;

UPDATE Product
SET 
    imageUrl = 'https://image.hsv-tech.io/1987x0/bbx/l_oreal_youth_code_skin_activating_ferment_pre-essence_85c73a4dbb374bdfa154e58cc82491d1.png', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 9;

UPDATE Product
SET 
    imageUrl = 'https://media.hcdn.vn/wysiwyg/HaNguyen1/kem-chong-nang-caryophy-duong-am-ngua-mun-50ml-1.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 10;
GO

UPDATE Product
SET 
    imageUrl = 'https://saolamdep.com/wp-content/uploads/2020/12/nuoc-tay-trang-caryophy-smart-cleansing-water-1.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 11;

UPDATE Product
SET 
    imageUrl = 'https://product.hstatic.net/200000617989/product/em-chong-nang-innisfree-intensive-triple-shield-sunscreen-spf50-50ml-1_cface35536294a6eadf125824f66a945.png', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 12;

UPDATE Product
SET 
    imageUrl = 'https://cf.shopee.vn/file/vn-11134208-7r98o-lve0srkx5a3o56', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 13;

UPDATE Product
SET 
    imageUrl = 'https://bizweb.dktcdn.net/100/379/640/products/12159808-4374691895361872.jpg?v=1583829474730', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 14;

UPDATE Product
SET 
    imageUrl = 'https://nuty.vn/Data/Sites/1/Product/6949/12.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 15;

UPDATE Product
SET 
    imageUrl = 'https://down-vn.img.susercontent.com/file/vn-11134207-7ras8-mbcabpqgp8z73b@resize_w450_nl.webp', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 16;

UPDATE Product
SET 
    imageUrl = 'https://sdcdn.io/mac/us/mac_sku_SYM601_1x1_0.png?width=1080&height=1080', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 17;

UPDATE Product
SET 
    imageUrl = 'https://salt.tikicdn.com/cache/w300/ts/product/a4/40/56/88219c597fb87a2c3567fc1c3530347c.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 18;

UPDATE Product
SET 
    imageUrl = 'https://product.hstatic.net/1000274973/product/to_resveratrol_3__ferulic_acid_3__30ml_9ba6c85de2234485ac0c26ec66aff46b.png', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 19;

UPDATE Product
SET 
    imageUrl = 'https://bizweb.dktcdn.net/thumb/large/100/194/749/files/moi3-b5571c48-042c-48e9-9bd8-ac2b46b2b2d0.jpg?v=1558948126249', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 20;
GO

UPDATE Product
SET 
    imageUrl = 'https://kobecashop.com/wp-content/uploads/2022/02/kem-chong-nang-kiem-dau-la-roche-posay-anthelios-anti-shine-gel-cream-dry-touch-finish-mattifying-effect-spf50.webp', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 21;

UPDATE Product
SET 
    imageUrl = 'https://bizweb.dktcdn.net/thumb/1024x1024/100/479/330/products/duong-chat-chong-nang-l-oreal-paris-uv-defender-uv-serum-protector-invisible-fluid-spf50-pa-long-uva-14-650a4fefa1930-1500-keep-ratio-90-jpeg.jpg?v=1727432923410', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 22;

UPDATE Product
SET 
    imageUrl = 'https://file.hstatic.net/1000006063/file/954_2f05f7d380f446d88f90e69176b17639_master.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 23;

UPDATE Product
SET 
    imageUrl = 'https://vongroup.vn/wp-content/uploads/2019/04/L%E2%80%99Oreal-Pure-Clay-Mask-Anti-Pores.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 24;

UPDATE Product
SET 
    imageUrl = 'https://www.guardian.com.vn/media/catalog/product/cache/30b2b44eba57cd45fd3ef9287600968e/1/_/1_30_2.png', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 25;

UPDATE Product
SET 
    imageUrl = 'https://vn-test-11.slatic.net/p/1ee58b9ab4d1d23cc6206605bc6c45ec.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 26;

UPDATE Product
SET 
    imageUrl = 'https://www.guardian.com.vn/media/catalog/product/cache/30b2b44eba57cd45fd3ef9287600968e/3/0/3026260.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 27;

UPDATE Product
SET 
    imageUrl = 'https://product.hstatic.net/1000274973/product/web__45__ed7fd503bed244bb9d029401bcf4664b.png', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 28;

UPDATE Product
SET 
    imageUrl = 'https://media.hcdn.vn/catalog/product/g/o/google-shopping-nuoc-can-bang-vichy-giam-bong-dau-se-lo-chan-long-200ml-1_img_450x450_31d6f9_fit_center.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 29;

UPDATE Product
SET 
    imageUrl = 'https://cdn.vuahanghieu.com/unsafe/0x900/left/top/smart/filters:quality(90)/https://admin.vuahanghieu.com/upload/product/2023/06/kem-lot-chong-nang-mac-lightful-c-c-coral-grass-tinted-primer-spf-45-30ml-649ab1e8edfdb-27062023165448.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 30;
GO

UPDATE Product
SET 
    imageUrl = 'https://myphamlan.vn/wp-content/uploads/2023/10/kem-chong-nang-bi-dao-the-cocoon-myphamlan.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 31;

UPDATE Product
SET 
    imageUrl = 'https://www.innisfree.vn/static/upload/product/product/609_ID0101_2.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 32;

UPDATE Product
SET 
    imageUrl = 'https://sg-live-01.slatic.net/p/005898b813c39388e73fb4e696648794.jpg_525x525q80.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 33;

UPDATE Product
SET 
    imageUrl = 'https://media.hcdn.vn/wysiwyg/Chau/serum-vichy-ho-tro-tre-hoa-va-san-chac-da-30ml-1.jpg',
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 34;

UPDATE Product
SET 
    imageUrl = 'https://storage.beautyfulls.com/uploads-1/avatar/product/1200x/2022/06/21/figure-1655803035914.png', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 35;

UPDATE Product
SET 
    imageUrl = 'https://cdn.vuahanghieu.com/unsafe/0x900/left/top/smart/filters:quality(90)/https://admin.vuahanghieu.com/upload/product/2021/01/kem-duong-tre-hoa-da-la-roche-posay-redermic-c10-30ml-60112ba4b7bd4-27012021160020.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 36;

UPDATE Product
SET 
    imageUrl = 'https://salt.tikicdn.com/cache/w300/ts/product/3c/42/99/44340367a144294ec54993a0efe2ef11.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 37;

UPDATE Product
SET 
    imageUrl = 'https://cdn.vuahanghieu.com/unsafe/0x500/left/top/smart/filters:quality(90)/https://admin.vuahanghieu.com/upload/product/2023/06/dau-tay-trang-mac-hyper-real-fresh-canvas-cleansing-oil-200ml-647ea8d8c6102-06062023103240.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 38;

UPDATE Product
SET 
    imageUrl = 'https://media.hasaki.vn/wysiwyg/HaNguyen/nuoc-can-bang-la-roche-posay-giau-khoang-cho-da-dau-200ml-1.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 39;

UPDATE Product
SET 
    imageUrl = 'https://i.ytimg.com/vi/vEXiIvbJftw/maxresdefault.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 40;
GO

UPDATE Product
SET 
    imageUrl = 'https://product.hstatic.net/200000530637/product/501283742_1236333211175161_176757721889867688_n_7ec6688f85894467aa01c4f14391073d_large.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 41;

UPDATE Product
SET 
    imageUrl = 'https://product.hstatic.net/200000232425/product/upload_26626e7165b8473b9656172497cb292f_master.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 42;

UPDATE Product
SET 
    imageUrl = 'https://kyo.vn/wp-content/uploads/2019/05/Kem-chong-nang-Vichy-Ideal-Soleil-SPF-50-Mattifying-Face-Fluid-Dry-Touch-2.gif', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 43;

UPDATE Product
SET 
    imageUrl = 'https://ordinary.com.vn/wp-content/uploads/2021/01/the-ordinary-retinol-in-squalane-0.5.jpg',
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 44;

UPDATE Product
SET 
    imageUrl = 'https://lipstick.vn/wp-content/uploads/2018/07/Son-Loreal-251-Wisteria-Rose.png', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 45;

UPDATE Product
SET 
    imageUrl = 'https://file.hstatic.net/200000551679/file/sg-11134207-7rbk0-ll02gnlvzznsa0_cc9a4c9e7fec4c63af6b336331611e18_1024x1024.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 46;

UPDATE Product
SET 
    imageUrl = 'https://dep7ngay.vn/cdn/shop/products/6541866107089-39270532939985_1200x1200.jpg?v=1677916093', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 47;

UPDATE Product
SET 
    imageUrl = 'https://image.hsv-tech.io/1987x0/bbx/products/7711cb00-7de9-4fdb-860b-726098498c99.webp', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 48;

UPDATE Product
SET 
    imageUrl = 'https://product.hstatic.net/1000006063/product/cica_aaf736a213504754bf82b6441e560a10_1024x1024.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 49;

UPDATE Product
SET 
    imageUrl = 'https://zia.com.vn/wp-content/uploads/2025/01/0-1-14.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 50;
GO

UPDATE Product
SET 
    imageUrl = 'https://image.cocoonvietnam.com/uploads/slide_3_ae195d3404.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 51;

UPDATE Product
SET 
    imageUrl = 'https://product.hstatic.net/200000868185/product/229_dignitas__8e32969200154a6e9e6c388df92aaf82_master.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 52;

UPDATE Product
SET 
    imageUrl = 'https://product.hstatic.net/200000551679/product/hadalabo_sua_rua_mat_advanced_nourish_hyaluronic_acid_cleanser__2__47b6e187575143e78dee0c2336cae509_1024x1024.png', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 53;

UPDATE Product
SET 
    imageUrl = 'https://rohto.com.vn/images/2024/kem-duong-cai-thien-dau-hieu-lao-hoa-hada-labo-pro-aging-retinol-b3-cream-1.jpg',
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 54;

UPDATE Product
SET 
    imageUrl = 'https://encrypted-tbn0.gstatic.com/images?q=tbn:ANd9GcREUoXYcyohEz9EC8i1Gx8tLccQ2jA75LtVXA&s', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 55;

UPDATE Product
SET 
    imageUrl = 'https://encrypted-tbn0.gstatic.com/images?q=tbn:ANd9GcTWhMAwDTbXIlBlVWIMbcVLnXAYaQLO-MgePQ&s', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 56;

UPDATE Product
SET 
    imageUrl = 'https://product.hstatic.net/1000006063/product/loreal_kem_duong_a37f7d267e824d4ea0ff98801aae35b1_1024x1024.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 57;

UPDATE Product
SET 
    imageUrl = 'https://product.hstatic.net/1000296801/product/son-kem-li-innisfree-vivid-cotton-ink-2019-mau-14.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 58;

UPDATE Product
SET 
    imageUrl = 'https://www.innisfree.vn/static/upload/product/product/13_ID0101_2.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 59;

UPDATE Product
SET 
    imageUrl = 'https://media.hcdn.vn/catalog/product/g/o/google-shopping-nuoc-can-bang-cocoon-sen-hau-giang-lam-diu-da-nhay-cam-310ml-1716805188_img_450x450_31d6f9_fit_center.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 60;
GO

UPDATE Product
SET 
    imageUrl = 'https://media.hcdn.vn/wysiwyg/HaNguyen/tinh-chat-vichy-cai-thien-nep-nhan-lam-san-chac-tre-hoa-lan-da-30ml-2.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 61;

UPDATE Product
SET 
    imageUrl = 'https://image.hsv-tech.io/1920x0/bbx/common/8b856d84-74bf-400b-8da3-1b2841a18564.webp', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 62;

UPDATE Product
SET 
    imageUrl = 'https://image.cocoonvietnam.com/uploads/IMG_20231027_112936_28c0bc9417.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 63;

UPDATE Product
SET 
    imageUrl = 'https://product.hstatic.net/1000025647/product/mac_563_306437acd6944ae9a3f6c87a3bd2cf3e.jpg',
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 64;

UPDATE Product
SET 
    imageUrl = 'https://image.cocoonvietnam.com/uploads/29892178_slide_2_1d91cc459b.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 65;

UPDATE Product
SET 
    imageUrl = 'https://cdn.upharma.vn/unsafe/3840x0/filters:quality(90)/san-pham/17196.png', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 66;

UPDATE Product
SET 
    imageUrl = 'https://edbeauty.vn/wp-content/uploads/2024/09/Duong-chat-giam-tham-nam-va-sang-da-Laroche-posay-Mela-B3-Serum-2.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 67;

UPDATE Product
SET 
    imageUrl = 'https://www.laroche-posay.sg/-/media/project/loreal/brand-sites/lrp/apac/sg/products/cicaplast/cicaplast-masque-b5/larocheposay-product-healing-cicaplast-b5masque-5x25g-3337875599535-fws.png', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 68;

UPDATE Product
SET 
    imageUrl = 'https://cdn.jarrolds.co.uk/brands/mac/773602655816_8%7Bw=1000,h=1000%7D.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 69;

UPDATE Product
SET 
    imageUrl = 'https://product.hstatic.net/1000296801/product/tinh-chat-duong-am-vichy-mineral-89_1306603c507f4e6b86269fcb6dc61a99_1024x1024.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 70;
GO

UPDATE Product
SET 
    imageUrl = 'https://encrypted-tbn0.gstatic.com/images?q=tbn:ANd9GcTo1DcAUIyta5Rl9sZzFGEG6ebgSIL9U8OyBg&s', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 71;

UPDATE Product
SET 
    imageUrl = 'https://mint07.com/wp-content/uploads/2020/08/mat-na-innisfree-super-volcanic-pore-clay-mask-100ml-7.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 72;

UPDATE Product
SET 
    imageUrl = 'https://bizweb.dktcdn.net/thumb/1024x1024/100/479/101/products/image-1757669882758.png?v=1757669930280', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 73;

UPDATE Product
SET 
    imageUrl = 'https://encrypted-tbn0.gstatic.com/images?q=tbn:ANd9GcTQ4zky6VxalLhEFC6kjmXk_JPKFpCeHSFL9Q&s',
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 74;

UPDATE Product
SET 
    imageUrl = 'https://www.innisfree.vn/static/upload/product/product/564_ID0101_2.png', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 75;

UPDATE Product
SET 
    imageUrl = 'https://vongroup.vn/wp-content/uploads/2020/03/VG-Mat-na-bun-khoang-Vichy-Purete-Thermale-Clay-Mask-75ml.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 76;

UPDATE Product
SET 
    imageUrl = 'https://encrypted-tbn0.gstatic.com/images?q=tbn:ANd9GcS6-tKja_xhPa2vDWdNL_kmEF-8smz5elP2EA&s', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 77;

UPDATE Product
SET 
    imageUrl = 'https://encrypted-tbn0.gstatic.com/images?q=tbn:ANd9GcQCWtpw_MVck8s0EhboLScsNiFU54gwI4odMw&s', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 78;

UPDATE Product
SET 
    imageUrl = 'https://limese.com/cdn/shop/files/240222_snail_serum_moodshot_020_f0c87521-70a8-4028-bf66-13806ebdc8d3_720x.jpg?v=1729921570', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 79;

UPDATE Product
SET 
    imageUrl = 'https://product.hstatic.net/1000006063/product/03_5adf0598591d4f4fb7ce8b77757c583f_1024x1024.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 80;
GO

UPDATE Product
SET 
    imageUrl = 'https://cdn.vuahanghieu.com/unsafe/0x900/left/top/smart/filters:quality(90)/https://admin.vuahanghieu.com/upload/product/2023/06/kem-lot-chong-nang-mac-lightful-c-c-coral-grass-tinted-primer-spf-45-30ml-649ab0cf0044a-27062023165007.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 81;

UPDATE Product
SET 
    imageUrl = 'https://image.hsv-tech.io/1987x0/bbx/common/ce722499-55c8-436f-8195-285772a491eb.webp', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 82;

UPDATE Product
SET 
    imageUrl = 'https://product.hstatic.net/200000551679/product/sg-11134207-7rd6h-lusuj0o3nvrac2_f523c6b7baa3466ab277921e35819965_1024x1024.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 83;

UPDATE Product
SET 
    imageUrl = 'https://medias.watsons.vn/publishing/WTCVN-214620-side-zoom.jpg?version=1746715993',
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 84;

UPDATE Product
SET 
    imageUrl = 'https://image.hsv-tech.io/1987x0/bbx/common/c00608eb-c0b4-466c-877f-0268682c9f28.webp', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 85;

UPDATE Product
SET 
    imageUrl = 'https://www.guardian.com.vn/media/catalog/product/cache/30b2b44eba57cd45fd3ef9287600968e/v/n/vn-11134207-7r98o-lsw9qmu11splad.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 86;

UPDATE Product
SET 
    imageUrl = 'https://cdn-images.kiotviet.vn/myphamusavn1/1c4be5aef05744be9c230c0c1dd930ae.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 87;

UPDATE Product
SET 
    imageUrl = 'https://file.hstatic.net/1000006063/file/182_e9b5023e8b1845babb94583e28bb18a7_master_copy_d3282d623e9e43dd9cb9d45c40e34c52.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 88;

UPDATE Product
SET 
    imageUrl = 'https://mint07.com/wp-content/uploads/2020/08/kem-duong-innisfree-tra-xanh-green-tea-balancing-cream-5.jpeg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 89;

UPDATE Product
SET 
    imageUrl = 'https://product.hstatic.net/200000725895/product/upload_ed945f178c404f4f8bc9167231369470.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 90;
GO

UPDATE Product
SET 
    imageUrl = 'https://www.lemon8-app.com/seo/image?item_id=7145835999149556226&index=3&sign=4cc9a25c503f28948cc58c33a3d95197', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 91;

UPDATE Product
SET 
    imageUrl = 'https://product.hstatic.net/1000006063/product/3_bcf303f64a36454d88ac20b51b176e8a_1024x1024.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 92;

UPDATE Product
SET 
    imageUrl = 'https://cdn.tgdd.vn/Files/2022/06/10/1438612/kem-chong-nang-hada-labo-co-tot-khong-co-nhung-loai-nao-202206101116187037.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 93;

UPDATE Product
SET 
    imageUrl = 'https://product.hstatic.net/1000006063/product/bt_230_bb0a6ed92af94f97b60a3900f4e05070_1024x1024.jpg',
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 94;

UPDATE Product
SET 
    imageUrl = 'https://product.hstatic.net/1000006063/product/vn-11134207-7qukw-lfjjcdtqr1x1ce_7ee238befd8747608d1ddc88d37f2f26_1024x1024.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 95;

UPDATE Product
SET 
    imageUrl = 'https://img.lazcdn.com/g/p/e44c845685eed75318df1e706c248ae0.jpg_720x720q80.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 96;

UPDATE Product
SET 
    imageUrl = 'https://media.hcdn.vn/wysiwyg/MaiQuynh/serum-caryophy-giam-mun-mo-tham-se-lo-chan-long-30ml-2.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 97;

UPDATE Product
SET 
    imageUrl = 'https://bizweb.dktcdn.net/thumb/1024x1024/100/482/555/products/thiet-ke-chua-co-ten-2024-06-30t232917-811.png?v=1719765033817', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 98;

UPDATE Product
SET 
    imageUrl = 'https://media.hcdn.vn/wysiwyg/Chau/kem-rua-mat-hada-labo-duong-am-cho-moi-loai-da-1.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 99;

UPDATE Product
SET 
    imageUrl = 'https://media.hcdn.vn/wysiwyg/MaiQuynh/nuoc-tay-trang-bi-dao-cocoon-lam-sach-giam-dau-2.jpg', 
    updatedAt = GETDATE() -- Ghi nhận thời gian cập nhật
WHERE 
    productId = 100;
GO

-- Đảm bảo bạn đã chạy Stored Procedure này vào database MyPhamStore
IF OBJECT_ID('sp_CreateNewImportReceipt', 'P') IS NOT NULL
    DROP PROCEDURE sp_CreateNewImportReceipt;
GO
CREATE PROCEDURE sp_CreateNewImportReceipt
    @supplierId INT,
    @staffId INT,
    @note NVARCHAR(500),
    @importDetails NVARCHAR(MAX), -- JSON chuỗi chi tiết nhập hàng
    @totalAmount DECIMAL(12,2)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @importId INT;

    -- Kiểm tra quyền Staff/Admin
    IF NOT EXISTS (SELECT 1 FROM Account WHERE accountId = @staffId AND role IN ('Admin', 'Staff'))
    BEGIN
        RAISERROR (N'❌ Bạn không có quyền tạo phiếu nhập.', 16, 1);
        RETURN;
    END

    -- BẮT ĐẦU TRANSACTION ĐỂ ĐẢM BẢO TÍNH TOÀN VẸN DỮ LIỆU
    BEGIN TRY
        BEGIN TRANSACTION;

        -- 1. TẠO PHIẾU NHẬP KHO CHÍNH (ImportReceipt)
        INSERT INTO ImportReceipt (supplierId, staffId, note, totalAmount, importDate)
        VALUES (@supplierId, @staffId, @note, @totalAmount, GETDATE()); 

        SET @importId = SCOPE_IDENTITY();

        -- 2. CHÈN CHI TIẾT PHIẾU NHẬP (ImportReceiptDetail)
        INSERT INTO ImportReceiptDetail (importId, productId, quantity, unitCost)
        SELECT
            @importId,
            JSON_VALUE(value, '$.ProductId'),
            JSON_VALUE(value, '$.Quantity'),
            JSON_VALUE(value, '$.UnitCost')
        FROM OPENJSON(@importDetails)
        WHERE CAST(JSON_VALUE(value, '$.Quantity') AS INT) > 0 
          AND CAST(JSON_VALUE(value, '$.UnitCost') AS DECIMAL(12,2)) >= 0;

        -- 3. CẬP NHẬT TỒN KHO (Do Trigger trg_IncreaseStock_OnImport sẽ tự động chạy)
        -- *LƯU Ý: Vì bạn đang dùng Trigger AFTER INSERT, việc chèn ở B2 sẽ tự động cập nhật Stock. 
        -- Nếu không có Trigger, phải thêm UPDATE Product SET stock = stock + quantity TẠI ĐÂY.

        COMMIT TRANSACTION;
        
        -- Trả về ID mới để có thể dùng cho log hoặc thông báo
        SELECT @importId AS NewImportId; 

    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        
        -- Ném lỗi ra ngoài cho C# bắt
        THROW; 
    END CATCH
END;
GO

-- Kiểm tra cấu trúc bảng LookbookProduct
SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('LookbookProduct');

ALTER TABLE UserProfile
ADD AvatarUrl NVARCHAR(255) NULL;

ALTER TABLE Blog
ADD imageUrl NVARCHAR(255) NULL;

-- TRONG STRORED PROCEDURE sp_CreateNewImportReceipt:

-- 2. CHÈN CHI TIẾT PHIẾU NHẬP (ImportReceiptDetail)
INSERT INTO ImportReceiptDetail (importId, productId, quantity, unitCost)
SELECT
    @importId,
    -- 🔥 PHẢI SỬ DỤNG TÊN THUỘC TÍNH PASCALCASE TỪ C# VIEWMODEL
    CAST(JSON_VALUE(value, '$.ProductId') AS INT),
    CAST(JSON_VALUE(value, '$.Quantity') AS INT),
    CAST(JSON_VALUE(value, '$.UnitCost') AS DECIMAL(12,2))
FROM OPENJSON(@importDetails)
WHERE CAST(JSON_VALUE(value, '$.Quantity') AS INT) > 0;

SELECT lookbookName, imageUrl FROM Lookbook;
