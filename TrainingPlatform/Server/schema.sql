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
    username VARCHAR(32) NOT NULL UNIQUE,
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
    FOREIGN KEY (position_code) REFERENCES positions(code)
);
CREATE TABLE IF NOT EXISTS sessions (
    token_hash BINARY(32) PRIMARY KEY,
    user_id INT NOT NULL,
    revision INT NOT NULL,
    expires_at DATETIME NOT NULL,
    FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE,
    INDEX (expires_at)
);
