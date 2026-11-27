export type RoleName = 'Admin' | 'Instructor' | 'Student';

export interface UserSummary {
  id: number;
  fullName: string;
  email: string;
  role: RoleName | string;
  roles: string[];
  avatarUrl?: string;
  headline?: string;
  bio?: string;
  phoneNumber?: string;
  isLocked: boolean;
  createdAt?: string;
}

export interface AuthResponse {
  accessToken: string;
  refreshToken: string;
  expiresAt: string;
  user: UserSummary;
}

export interface PagedResult<T> {
  items: T[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasPrevious: boolean;
  hasNext: boolean;
}

export interface Category {
  id: number;
  name: string;
  slug: string;
  description?: string;
  icon?: string;
  displayOrder: number;
  isActive: boolean;
  courseCount: number;
}

export interface Course {
  id: number;
  title: string;
  slug: string;
  shortDescription?: string;
  description: string;
  thumbnailUrl?: string;
  previewVideoUrl?: string;
  instructorId: number;
  instructorName: string;
  instructorAvatarUrl?: string;
  instructorHeadline?: string;
  categoryId?: number;
  categoryName?: string;
  price: number;
  discountPrice?: number;
  effectivePrice: number;
  level: string;
  language: string;
  requirements?: string;
  learningObjectives?: string;
  status: string;
  rejectionReason?: string;
  isPublished: boolean;
  isFeatured: boolean;
  totalDurationMinutes: number;
  averageRating: number;
  reviewCount: number;
  enrollmentCount: number;
  lessonCount: number;
  createdAt: string;
  publishedAt?: string;
}

export interface CourseSection {
  id: number;
  courseId: number;
  title: string;
  description?: string;
  order: number;
  lessons: CourseLessonSummary[];
}

export interface CourseLessonSummary {
  id: number;
  sectionId?: number;
  title: string;
  durationSeconds: number;
  order: number;
  isFreePreview: boolean;
  isPublished: boolean;
  hasQuiz: boolean;
  resourceCount: number;
}

export interface CourseReview {
  id: number;
  userId: number;
  userName: string;
  userAvatarUrl?: string;
  rating: number;
  comment?: string;
  isVisible: boolean;
  createdAt: string;
}

export interface CourseDetail extends Course {
  instructorBio?: string;
  instructorTotalCourses: number;
  instructorTotalStudents: number;
  isEnrolled: boolean;
  isInWishlist: boolean;
  progressPercent: number;
  sections: CourseSection[];
  recentReviews: CourseReview[];
  relatedCourses: Course[];
}

export interface LessonResource {
  id: number;
  lessonId: number;
  storedFileId?: number;
  title: string;
  fileUrl: string;
  fileType: string;
  fileSizeBytes: number;
}

export interface Lesson {
  id: number;
  courseId: number;
  sectionId?: number;
  title: string;
  content?: string;
  videoUrl?: string;
  durationSeconds: number;
  order: number;
  isFreePreview: boolean;
  isPublished: boolean;
  questionCount: number;
  resources: LessonResource[];
}

export interface QuizOption {
  id: number;
  text: string;
  order: number;
  isCorrect?: boolean;
}

export interface QuizQuestion {
  id: number;
  question: string;
  explanation?: string;
  points: number;
  allowMultiple: boolean;
  order: number;
  options: QuizOption[];
}

export interface Quiz {
  id: number;
  courseId: number;
  lessonId?: number;
  title: string;
  description?: string;
  passingScore: number;
  timeLimitMinutes?: number;
  maxAttempts?: number;
  isPublished: boolean;
  questionCount: number;
  questions: QuizQuestion[];
}

export interface QuizAttempt {
  id: number;
  quizId: number;
  quizTitle: string;
  startedAt: string;
  submittedAt?: string;
  expiresAt?: string;
  score: number;
  correctCount: number;
  totalQuestions: number;
  passed: boolean;
  passingScore: number;
  timeSpentSeconds: number;
  isCompleted: boolean;
  results?: {
    questionId: number;
    isCorrect: boolean;
    selectedOptionIds: number[];
    correctOptionIds: number[];
    explanation?: string;
  }[];
}

export interface CartItem {
  id: number;
  courseId: number;
  title: string;
  slug: string;
  thumbnailUrl?: string;
  instructorName: string;
  originalPrice: number;
  effectivePrice: number;
  addedAt: string;
}

export interface Cart {
  id: number;
  couponCode?: string;
  couponMessage?: string;
  subtotalAmount: number;
  discountAmount: number;
  totalAmount: number;
  items: CartItem[];
}

export interface OrderItem {
  id: number;
  courseId: number;
  courseTitle: string;
  unitPrice: number;
  discountAmount: number;
  finalPrice: number;
}

export interface Payment {
  id: number;
  orderId: number;
  orderCode: string;
  transactionCode: string;
  provider: string;
  amount: number;
  currency: string;
  status: string;
  paymentUrl?: string;
  paidAt?: string;
  createdAt: string;
}

export interface Order {
  id: number;
  orderCode: string;
  userId: number;
  userName: string;
  userEmail: string;
  couponCode?: string;
  subtotalAmount: number;
  discountAmount: number;
  totalAmount: number;
  status: string;
  createdAt: string;
  paidAt?: string;
  items: OrderItem[];
  payments: Payment[];
}

export interface Certificate {
  id: number;
  courseId: number;
  certificateCode: string;
  studentName: string;
  courseTitle: string;
  instructorName: string;
  issuedAt: string;
  isRevoked: boolean;
  revokedReason?: string;
}

export interface NotificationItem {
  id: number;
  title: string;
  message: string;
  type: string;
  linkUrl?: string;
  isRead: boolean;
  createdAt: string;
}

export interface Coupon {
  id: number;
  code: string;
  description?: string;
  discountType: string;
  discountValue: number;
  maxDiscountAmount?: number;
  minOrderAmount?: number;
  usageLimit?: number;
  usedCount: number;
  startsAt: string;
  expiresAt: string;
  isActive: boolean;
  courseId?: number;
}
