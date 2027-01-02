CREATE TABLE IF NOT EXISTS roles (
    code VARCHAR(16) PRIMARY KEY, label VARCHAR(24) NOT NULL
);
CREATE TABLE IF NOT EXISTS positions (
    code VARCHAR(16) PRIMARY KEY, label VARCHAR(24) NOT NULL
);
INSERT IGNORE INTO roles VALUES ('admin','管理员'), ('employee','员工');
INSERT IGNORE INTO positions VALUES ('hall','前厅'), ('kitchen','后厨'), ('general','综合岗位');

CREATE TABLE IF NOT EXISTS users (
    id INT AUTO_INCREMENT PRIMARY KEY,
    username VARCHAR(32) NOT NULL,
    number VARCHAR(24) UNIQUE,
    name VARCHAR(40) NOT NULL,
    password_hash VARCHAR(255) NOT NULL,
    role VARCHAR(16) NOT NULL,
    position_code VARCHAR(16),
    hired DATE,
    enabled BOOLEAN NOT NULL DEFAULT TRUE,
    revision INT NOT NULL DEFAULT 1,
    created TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (role) REFERENCES roles(code),
    FOREIGN KEY (position_code) REFERENCES positions(code),
    UNIQUE KEY uk_users_username_role (username, role)
);
CREATE TABLE IF NOT EXISTS sessions (
    token_hash BINARY(32) PRIMARY KEY,
    user_id INT NOT NULL,
    revision INT NOT NULL,
    expires_at DATETIME NOT NULL,
    FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE,
    INDEX (expires_at)
);

CREATE TABLE IF NOT EXISTS assignments (
    id INT AUTO_INCREMENT PRIMARY KEY,
    user_id INT NOT NULL,
    issued_by INT NOT NULL,
    module VARCHAR(32) NOT NULL,
    title VARCHAR(60) NOT NULL,
    instructions VARCHAR(200) NOT NULL,
    due DATE NOT NULL,
    issued DATETIME NOT NULL,
    withdrawn DATETIME,
    FOREIGN KEY (user_id) REFERENCES users(id),
    FOREIGN KEY (issued_by) REFERENCES users(id),
    INDEX (user_id, due)
);

CREATE TABLE IF NOT EXISTS attempts (
    id INT AUTO_INCREMENT PRIMARY KEY,
    user_id INT NOT NULL,
    client_key CHAR(32) NOT NULL,
    assignment_id INT,
    module VARCHAR(32) NOT NULL,
    state VARCHAR(16) NOT NULL,
    started DATETIME NOT NULL,
    finished DATETIME,
    seconds INT NOT NULL DEFAULT 0,
    errors INT NOT NULL DEFAULT 0,
    score INT,
    summary TEXT NOT NULL,
    details TEXT NOT NULL,
    UNIQUE (user_id, client_key),
    FOREIGN KEY (user_id) REFERENCES users(id),
    FOREIGN KEY (assignment_id) REFERENCES assignments(id),
    INDEX (assignment_id, id)
);

-- 每轮保留当时的步骤与评分快照。仅在打开详情时加载。
CREATE TABLE IF NOT EXISTS practice_traces (
    attempt_id INT PRIMARY KEY,
    rule_version VARCHAR(32) NOT NULL,
    snapshot MEDIUMTEXT NOT NULL,
    FOREIGN KEY (attempt_id) REFERENCES attempts(id)
);

CREATE TABLE IF NOT EXISTS theory_runs (
    attempt_id INT PRIMARY KEY,
    paper MEDIUMTEXT NOT NULL,
    answers TEXT NOT NULL,
    step_count INT NOT NULL DEFAULT 0,
    revision INT NOT NULL DEFAULT 0,
    updated DATETIME NOT NULL,
    FOREIGN KEY (attempt_id) REFERENCES attempts(id)
);

CREATE TABLE IF NOT EXISTS coaching (
    attempt_id INT PRIMARY KEY,
    reviewed_by INT NOT NULL,
    note VARCHAR(160) NOT NULL,
    previous_due DATE NOT NULL,
    due DATE NOT NULL,
    reviewed DATETIME NOT NULL,
    FOREIGN KEY (attempt_id) REFERENCES attempts(id),
    FOREIGN KEY (reviewed_by) REFERENCES users(id)
);

-- 教学步骤、题库和评分标准按课程版本保存，已开卷的快照独立保存。
CREATE TABLE IF NOT EXISTS course_versions (
    module VARCHAR(32) NOT NULL,
    revision INT NOT NULL,
    content MEDIUMTEXT NOT NULL,
    published_by INT NULL,
    published_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (module, revision),
    FOREIGN KEY (published_by) REFERENCES users(id)
);
