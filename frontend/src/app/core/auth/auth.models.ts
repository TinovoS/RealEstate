/** Body of `POST /auth/login`. */
export interface LoginRequest {
  email: string;
  password: string;
}

/** Roles a user can pick when registering (Identity `UserRole`). */
export const USER_ROLES = ['Buyer', 'Seller', 'Broker'] as const;
export type UserRole = (typeof USER_ROLES)[number];

/** Body of `POST /auth/register`. */
export interface RegisterRequest {
  email: string;
  password: string;
  firstName: string;
  lastName: string;
  role: UserRole;
}

/** Response of `POST /auth/register` (Identity `UserRegistrationResponse`). */
export interface RegisterResponse {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  role: string;
}

/** Response of `POST /auth/login` (Identity `UserLoginResponse`). */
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

/** Body of `PATCH /users/{id}` (Identity `UserProfileUpdateRequest`). */
export interface UpdateProfileRequest {
  firstName: string;
  lastName: string;
}

/** Body of `PUT /users/{id}/password` (Identity `UserPasswordChangeRequest`). */
export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
}

/** Response of `GET /users/{id}` (Identity `UserProfileResponse`). */
export interface UserProfile {
  id: string;
  firstName: string;
  lastName: string;
  role: string;
}
