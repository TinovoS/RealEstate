/** Body of `POST /api/auth/login`. */
export interface LoginRequest {
  email: string;
  password: string;
}

/** Response of `POST /api/auth/login` (Identity `UserLoginResponse`). */
export interface LoginResponse {
  accessToken: string;
  expiresAt: string;
  userId: string;
  email: string;
  firstName: string;
  lastName: string;
  role: string;
  createdAt: string;
}

/** What the app keeps about the signed-in user. */
export interface Session {
  accessToken: string;
  expiresAt: string;
  userId: string;
  email: string;
  firstName: string;
  lastName: string;
  role: string;
}

/** Response of `GET /api/users/{id}` (Identity `UserProfileResponse`). */
export interface UserProfile {
  id: string;
  firstName: string;
  lastName: string;
  role: string;
}
