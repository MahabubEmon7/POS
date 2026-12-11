export interface UserProfile {
  id: string;
  fullName: string;
  username: string;
  email: string;
  role: string;
  branchId: string;
  branchName: string;
}

export interface AuthResponse {
  accessToken: string;
  refreshToken: string;
  expiresAtUtc: string;
  user: UserProfile;
}

export interface LoginRequest {
  identifier: string;
  password: string;
}

export interface PinLoginRequest {
  identifier: string;
  pin: string;
}
