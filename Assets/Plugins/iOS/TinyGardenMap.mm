#import <MapKit/MapKit.h>
#import <UIKit/UIKit.h>

extern "C" UIViewController *UnityGetGLViewController(void);

@interface TinyGardenPin : MKPointAnnotation
@property(nonatomic) NSUInteger gardenCount;
@property(nonatomic) CLLocationAccuracy largestAccuracy;
@property(nonatomic, copy) NSString *address;
@property(nonatomic) NSTimeInterval lookupTime;
@end
@implementation TinyGardenPin
@end

@interface TinyGardenMapController : UIViewController<MKMapViewDelegate>
@property(nonatomic, strong) NSDictionary *payload;
@property(nonatomic, strong) MKMapView *map;
@property(nonatomic, strong) MKReverseGeocodingRequest *reverseRequest API_AVAILABLE(ios(26.0));
@property(nonatomic, strong) CLGeocoder *legacyGeocoder;
@end

@implementation TinyGardenMapController
- (void)viewDidLoad
{
    [super viewDidLoad];
    self.title = @"Garden Map";
    self.navigationItem.leftBarButtonItem = [[UIBarButtonItem alloc]
        initWithTitle:@"Done" style:UIBarButtonItemStyleDone target:self action:@selector(closeMap)];
    self.map = [[MKMapView alloc] initWithFrame:self.view.bounds];
    self.map.autoresizingMask = UIViewAutoresizingFlexibleWidth | UIViewAutoresizingFlexibleHeight;
    self.map.delegate = self;
    [self.view addSubview:self.map];
    NSUInteger pinned = [self.payload[@"pins"] count];
    NSUInteger unpinned = [self.payload[@"unpinned"] unsignedIntegerValue];
    if (pinned == 0)
        self.navigationItem.prompt = unpinned ? @"No saved gardens have a GPS location yet" : @"Place a pot to add your first garden";
    else
        self.navigationItem.prompt = unpinned ? [NSString stringWithFormat:@"%lu mapped · %lu without a location",
            (unsigned long)pinned, (unsigned long)unpinned] : [self countLabel:pinned];

    NSMutableArray<TinyGardenPin *> *pins = [NSMutableArray array];
    NSArray<NSDictionary *> *entries = [self.payload[@"pins"] sortedArrayUsingComparator:^NSComparisonResult(NSDictionary *a, NSDictionary *b) {
        return [a[@"accuracy"] compare:b[@"accuracy"]];
    }];
    for (NSDictionary *entry in entries) {
        CLLocationCoordinate2D coordinate = CLLocationCoordinate2DMake(
            [entry[@"latitude"] doubleValue], [entry[@"longitude"] doubleValue]);
        TinyGardenPin *pin = nil;
        CLLocation *location = [[CLLocation alloc] initWithLatitude:coordinate.latitude longitude:coordinate.longitude];
        for (TinyGardenPin *candidate in pins) {
            CLLocation *center = [[CLLocation alloc] initWithLatitude:candidate.coordinate.latitude
                longitude:candidate.coordinate.longitude];
            double groupingRadius = fmin(35.0, fmax(18.0, [entry[@"accuracy"] doubleValue]));
            if ([location distanceFromLocation:center] <= groupingRadius) {
                pin = candidate;
                break;
            }
        }
        if (!pin) {
            pin = [[TinyGardenPin alloc] init];
            pin.coordinate = coordinate;
            [pins addObject:pin];
        }
        pin.gardenCount++;
        pin.largestAccuracy = MAX(pin.largestAccuracy, [entry[@"accuracy"] doubleValue]);
        pin.title = [self countLabel:pin.gardenCount];
    }
    [self.map addAnnotations:pins];
    if (pins.count == 1)
        [self.map setRegion:MKCoordinateRegionMakeWithDistance(pins[0].coordinate, 650, 650) animated:NO];
    else if (pins.count > 1)
        [self.map showAnnotations:pins animated:NO];
}

- (NSString *)countLabel:(NSUInteger)count
{
    return count == 1 ? @"1 garden" : [NSString stringWithFormat:@"%lu gardens", (unsigned long)count];
}

- (NSString *)coordinateLabel:(TinyGardenPin *)pin
{
    return [NSString stringWithFormat:@"%.5f, %.5f · ±%.0f m",
        pin.coordinate.latitude, pin.coordinate.longitude, pin.largestAccuracy];
}

- (NSString *)locationDetail:(TinyGardenPin *)pin
{
    return pin.address.length ? [NSString stringWithFormat:@"Near %@\nGPS accuracy ±%.0f m", pin.address,
        pin.largestAccuracy] : [self coordinateLabel:pin];
}

- (void)cancelAddressLookup
{
    if (@available(iOS 26.0, *)) {
        [self.reverseRequest cancel];
        self.reverseRequest = nil;
    }
    [self.legacyGeocoder cancelGeocode];
    self.legacyGeocoder = nil;
}

- (void)closeMap
{
    [self cancelAddressLookup];
    [self dismissViewControllerAnimated:YES completion:nil];
}

- (MKAnnotationView *)mapView:(MKMapView *)mapView viewForAnnotation:(id<MKAnnotation>)annotation
{
    if (![annotation isKindOfClass:TinyGardenPin.class] && ![annotation isKindOfClass:MKClusterAnnotation.class])
        return nil;
    MKMarkerAnnotationView *view = (MKMarkerAnnotationView *)[mapView dequeueReusableAnnotationViewWithIdentifier:@"GardenPin"];
    if (!view)
        view = [[MKMarkerAnnotationView alloc] initWithAnnotation:annotation reuseIdentifier:@"GardenPin"];
    view.annotation = annotation;
    view.markerTintColor = [UIColor colorWithRed:.19 green:.34 blue:.26 alpha:1];
    view.clusteringIdentifier = [annotation isKindOfClass:TinyGardenPin.class] ? @"Gardens" : nil;
    BOOL isGarden = [annotation isKindOfClass:TinyGardenPin.class];
    view.canShowCallout = isGarden;
    view.glyphText = nil;
    view.detailCalloutAccessoryView = nil;
    if (isGarden) {
        TinyGardenPin *pin = (TinyGardenPin *)annotation;
        view.glyphText = [NSString stringWithFormat:@"%lu", (unsigned long)pin.gardenCount];
        UILabel *label = [[UILabel alloc] init];
        label.font = [UIFont preferredFontForTextStyle:UIFontTextStyleSubheadline];
        label.numberOfLines = 0;
        label.text = [self locationDetail:pin];
        [label.widthAnchor constraintLessThanOrEqualToConstant:225].active = YES;
        view.detailCalloutAccessoryView = label;
    } else {
        NSUInteger total = 0;
        for (id<MKAnnotation> member in ((MKClusterAnnotation *)annotation).memberAnnotations)
            if ([member isKindOfClass:TinyGardenPin.class])
                total += ((TinyGardenPin *)member).gardenCount;
        view.glyphText = [NSString stringWithFormat:@"%lu", (unsigned long)total];
    }
    return view;
}

- (void)mapView:(MKMapView *)mapView didSelectAnnotationView:(MKAnnotationView *)view
{
    id<MKAnnotation> annotation = view.annotation;
    if ([annotation isKindOfClass:MKClusterAnnotation.class]) {
        [mapView deselectAnnotation:annotation animated:NO];
        [mapView showAnnotations:((MKClusterAnnotation *)annotation).memberAnnotations animated:YES];
        return;
    }
    if (![annotation isKindOfClass:TinyGardenPin.class])
        return;
    TinyGardenPin *pin = (TinyGardenPin *)annotation;
    UILabel *label = (UILabel *)view.detailCalloutAccessoryView;
    if (pin.address.length || NSDate.timeIntervalSinceReferenceDate - pin.lookupTime < 30)
        return;

    [self cancelAddressLookup];
    pin.lookupTime = NSDate.timeIntervalSinceReferenceDate;
    label.text = @"Finding street address…";
    CLLocation *location = [[CLLocation alloc] initWithLatitude:pin.coordinate.latitude longitude:pin.coordinate.longitude];
    void (^displayAddress)(NSString *) = ^(NSString *address) {
        if (address.length)
            pin.address = address;
        if (view.annotation == pin && [mapView.selectedAnnotations containsObject:pin]) {
            label.text = [self locationDetail:pin];
        }
    };
    if (@available(iOS 26.0, *)) {
        self.reverseRequest = [[MKReverseGeocodingRequest alloc] initWithLocation:location];
        if (!self.reverseRequest) {
            displayAddress(nil);
            return;
        }
        [self.reverseRequest getMapItemsWithCompletionHandler:^(NSArray<MKMapItem *> *items, NSError *error) {
            displayAddress(error ? nil : items.firstObject.address.fullAddress);
        }];
    } else {
#pragma clang diagnostic push
#pragma clang diagnostic ignored "-Wdeprecated-declarations"
        self.legacyGeocoder = [[CLGeocoder alloc] init];
        [self.legacyGeocoder reverseGeocodeLocation:location completionHandler:^(NSArray<CLPlacemark *> *places, NSError *error) {
            CLPlacemark *place = error ? nil : places.firstObject;
            NSMutableArray<NSString *> *parts = [NSMutableArray array];
            if (place.thoroughfare.length) {
                [parts addObject:place.subThoroughfare.length ?
                    [NSString stringWithFormat:@"%@ %@", place.subThoroughfare, place.thoroughfare] : place.thoroughfare];
            }
            for (NSString *part in @[place.subLocality ?: @"", place.locality ?: @"", place.administrativeArea ?: @""])
                if (part.length && ![parts containsObject:part])
                    [parts addObject:part];
            displayAddress([parts componentsJoinedByString:@", "]);
        }];
#pragma clang diagnostic pop
    }
}

@end

extern "C" void TinyGardenShowMap(const char *payload)
{
    if (!payload)
        return;
    NSData *data = [[NSString stringWithUTF8String:payload] dataUsingEncoding:NSUTF8StringEncoding];
    NSDictionary *mapData = [NSJSONSerialization JSONObjectWithData:data options:0 error:nil];
    if (![mapData isKindOfClass:NSDictionary.class])
        return;
    dispatch_async(dispatch_get_main_queue(), ^{
        UIViewController *presenter = UnityGetGLViewController();
        if (!presenter || presenter.presentedViewController)
            return;
        TinyGardenMapController *map = [[TinyGardenMapController alloc] init];
        map.payload = mapData;
        UINavigationController *navigation = [[UINavigationController alloc] initWithRootViewController:map];
        navigation.modalPresentationStyle = UIModalPresentationFullScreen;
        UINavigationBarAppearance *appearance = [[UINavigationBarAppearance alloc] init];
        [appearance configureWithOpaqueBackground];
        appearance.backgroundColor = [UIColor colorWithRed:.98 green:.94 blue:.84 alpha:1];
        UIColor *forest = [UIColor colorWithRed:.19 green:.34 blue:.26 alpha:1];
        appearance.titleTextAttributes = @{NSForegroundColorAttributeName: forest};
        navigation.navigationBar.standardAppearance = appearance;
        navigation.navigationBar.scrollEdgeAppearance = appearance;
        navigation.navigationBar.tintColor = forest;
        [presenter presentViewController:navigation animated:YES completion:nil];
    });
}
